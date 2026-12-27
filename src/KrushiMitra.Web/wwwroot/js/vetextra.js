(function () {
  // speak into a field; the button stays hidden where the browser has no speech recognition
  var SR = window.SpeechRecognition || window.webkitSpeechRecognition;
  if (SR) document.querySelectorAll('[data-mic]').forEach(function (b) {
    var field = document.getElementById(b.dataset.mic); if (!field) return;
    b.hidden = false;
    b.addEventListener('click', function () {
      var r = new SR(); r.lang = ({ mr: 'mr-IN', hi: 'hi-IN', en: 'en-IN' })[document.documentElement.lang] || 'mr-IN';
      r.onresult = function (e) { field.value = (field.value ? field.value + ' ' : '') + e.results[0][0].transcript; field.dispatchEvent(new Event('input', { bubbles: true })); };
      r.start();
    });
  });

  // a saved bill page means the draft reached the server, so it can be thrown away
  var done = document.querySelector('[data-clear-draft]');
  if (done && sessionStorage.getItem(done.dataset.clearDraft)) { localStorage.removeItem(done.dataset.clearDraft); sessionStorage.removeItem(done.dataset.clearDraft); }

  var form = document.querySelector('form[data-draft]'); if (!form) return;
  var key = form.dataset.draft, bar = document.getElementById('draftBar'), offline = document.getElementById('offlineNote');
  function fields() { return Array.prototype.filter.call(form.elements, function (f) { return f.name && f.type !== 'hidden' && f.type !== 'file' && f.type !== 'submit' && f.type !== 'button'; }); }
  function read() { try { return JSON.parse(localStorage.getItem(key)); } catch (e) { return null; } }
  if (read()) bar.hidden = false;

  function save() {
    var d = {};
    fields().forEach(function (f) { d[f.name] = f.type === 'checkbox' ? f.checked : f.value; });
    if (d.FarmerName || d.Disease) localStorage.setItem(key, JSON.stringify(d));
  }
  form.addEventListener('input', save);
  form.addEventListener('change', save);

  document.getElementById('draftDrop').addEventListener('click', function () { localStorage.removeItem(key); bar.hidden = true; });
  document.getElementById('draftLoad').addEventListener('click', function () {
    var d = read(); if (!d) return;
    function put(f) { if (!(f.name in d)) return; if (f.type === 'checkbox') f.checked = d[f.name]; else f.value = d[f.name]; }
    var list = fields();
    list.forEach(put);
    // choosing a medicine fills its usual rate, so the saved quantity and rate are put back afterwards
    list.filter(function (f) { return f.classList.contains('med'); }).forEach(function (s) {
      if (s.value) s.closest('.medline').hidden = false;
      s.dispatchEvent(new Event('change', { bubbles: true }));
    });
    list.forEach(put);
    form.dispatchEvent(new Event('input', { bubbles: true }));
    bar.hidden = true;
  });

  form.addEventListener('submit', function (e) {
    save();
    if (!navigator.onLine) { e.preventDefault(); offline.hidden = false; return; }
    sessionStorage.setItem(key, '1');
  });
  window.addEventListener('online', function () { offline.hidden = true; });
})();
