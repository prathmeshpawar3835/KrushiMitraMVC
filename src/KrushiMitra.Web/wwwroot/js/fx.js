// small effects on every page; all of them stay off when motion is turned off
(function () {
  // pie: pointing at a slice or its name marks both
  document.querySelectorAll('.pie').forEach(function (p) {
    function mark(i, on) { p.querySelectorAll('[data-i="' + i + '"]').forEach(function (e) { e.classList.toggle('hot', on); }); }
    p.querySelectorAll('[data-i]').forEach(function (e) {
      e.addEventListener('pointerenter', function () { mark(e.dataset.i, true); });
      e.addEventListener('pointerleave', function () { mark(e.dataset.i, false); });
    });
  });
  if (window.matchMedia('(prefers-reduced-motion: reduce)').matches || document.documentElement.hasAttribute('data-still')) return;

  // ripple from where a button is pressed
  document.addEventListener('pointerdown', function (ev) {
    var b = ev.target.closest && ev.target.closest('.btn'); if (!b) return;
    var r = b.getBoundingClientRect(), d = Math.max(r.width, r.height), s = document.createElement('span');
    s.className = 'ripple'; s.style.width = s.style.height = d + 'px';
    s.style.left = (ev.clientX - r.left - d / 2) + 'px'; s.style.top = (ev.clientY - r.top - d / 2) + 'px';
    b.appendChild(s); setTimeout(function () { s.remove(); }, 650);
  });

  // numbers in the summary boxes count up; the text ends exactly as the server wrote it
  document.querySelectorAll('.kpi .v:not([data-count])').forEach(function (e) {
    if (e.children.length) return;
    var full = e.textContent, m = /^(\D*?)(\d[\d,]*)(\.\d+)?(\D*)$/.exec(full);
    if (!m || /-/.test(m[1])) return;
    var to = parseFloat((m[2] + (m[3] || '')).replace(/,/g, '')), digits = m[3] ? m[3].length - 1 : 0, t0 = null;
    if (!to) return;
    // a tab in the background gets no frames: the true figure must still be there
    setTimeout(function () { e.textContent = full; }, 1200);
    requestAnimationFrame(function step(t) {
      if (t0 === null) t0 = t;
      var p = Math.min(1, (t - t0) / 800);
      e.textContent = p < 1 ? m[1] + (to * (1 - Math.pow(1 - p, 3))).toLocaleString('en-IN', { minimumFractionDigits: digits, maximumFractionDigits: digits }) + m[4] : full;
      if (p < 1) requestAnimationFrame(step);
    });
  });
})();

// saved / error messages float in as toasts (without script they stay where the server put them)
(function () {
  var found = document.querySelectorAll('main > .alert.flash'); if (!found.length) return;
  var box = document.createElement('div'); box.className = 'toasts'; box.setAttribute('role', 'status'); document.body.appendChild(box);
  found.forEach(function (a) { box.appendChild(a); setTimeout(function () { a.classList.add('out'); setTimeout(function () { a.remove(); }, 350); }, 4500); });
})();

// while the next page is on its way: a progress line, a skeleton if it is slow, and a busy button on forms
(function () {
  var bar = document.getElementById('progress'), timer, give, busy;
  function done() { clearTimeout(timer); clearTimeout(give); document.documentElement.classList.remove('loading'); if (bar) bar.classList.remove('on'); if (busy) busy.classList.remove('busy'); }
  function start() {
    if (bar) bar.classList.add('on');
    timer = setTimeout(function () { document.documentElement.classList.add('loading'); }, 450);
    give = setTimeout(done, 9000); // a download or a cancelled request must never leave the page hidden
  }
  document.addEventListener('click', function (e) {
    var a = e.target.closest && e.target.closest('a[href]');
    if (!a || e.defaultPrevented || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || a.target || a.hasAttribute('download')) return;
    var u = new URL(a.href, location.href);
    if (u.origin !== location.origin || (u.pathname === location.pathname && u.hash) || /csv|download|export|photo|\.\w+$/i.test(u.pathname)) return;
    start();
  });
  // runs after the page's own handlers, so a form they stopped is left alone
  window.addEventListener('submit', function (e) { if (e.defaultPrevented) return; busy = e.submitter; if (busy) busy.classList.add('busy'); start(); });
  window.addEventListener('pageshow', done);
})();

// what stopped a save is shown in a box in front of the page, not only at the top of it
(function () {
  var errors = document.querySelectorAll('.alert.err.pop'); if (!errors.length || !window.HTMLDialogElement) return;
  var box = document.createElement('dialog'), ok = document.createElement('button');
  box.className = 'errbox';
  errors.forEach(function (e) { var p = document.createElement('p'); p.textContent = e.textContent.trim(); box.appendChild(p); });
  ok.type = 'button'; ok.className = 'btn'; ok.textContent = document.body.dataset.ok || 'OK';
  ok.addEventListener('click', function () { box.close(); });
  box.appendChild(ok); document.body.appendChild(box); box.showModal();
})();

// a list the form cannot do without, but with nothing in it yet: say so and show where to add the first one
document.querySelectorAll('main select[data-add]').forEach(function (s) {
  if (Array.prototype.some.call(s.options, function (o) { return o.value; })) return;
  var note = document.createElement('a');
  note.className = 'alert needs'; note.href = s.dataset.add; note.textContent = document.body.dataset.addFirst || '+';
  s.parentNode.appendChild(note); s.required = true;
});

// a button that removes something asks first
document.addEventListener('submit', function (e) {
  var f = e.target; if (f.dataset && f.dataset.confirm && !window.confirm(f.dataset.confirm)) e.preventDefault();
});
