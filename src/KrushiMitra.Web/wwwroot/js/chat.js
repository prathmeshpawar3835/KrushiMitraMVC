(function () {
  var fab = document.getElementById('chatFab'), box = document.getElementById('chat'); if (!fab || !box) return;
  var log = document.getElementById('chatLog'), form = document.getElementById('chatForm'), input = document.getElementById('chatInput');
  var hints = document.getElementById('chatHints'), loaded = false, busy = false;
  var token = form.querySelector('input[name=__RequestVerificationToken]').value;
  // answers are inserted as text only, so nothing the AI writes can run as markup
  function add(text, who) { var d = document.createElement('div'); d.className = 'msg ' + who; d.textContent = text.replace(/\*\*/g, ''); log.appendChild(d); log.scrollTop = log.scrollHeight; return d; }
  function toggle(open) { box.hidden = !open; fab.setAttribute('aria-expanded', open); fab.classList.toggle('open', open); if (open) { history(); input.focus(); } }
  async function history() {
    if (loaded) return; loaded = true;
    try {
      var r = await fetch('/Assistant/Recent', { credentials: 'same-origin' }); if (!r.ok) return;
      var items = await r.json(); if (items.length) hints.hidden = true;
      items.forEach(function (i) { add(i.question, 'me'); add(i.answer, 'bot'); });
    } catch (e) { loaded = false; }
  }
  async function ask(q) {
    q = q.trim(); if (!q || busy) return;
    busy = true; hints.hidden = true; input.value = ''; add(q, 'me');
    var wait = add(box.dataset.thinking, 'bot typing');
    try {
      var r = await fetch('/Assistant/Chat', { method: 'POST', credentials: 'same-origin', headers: { 'RequestVerificationToken': token }, body: new URLSearchParams({ question: q }) });
      if (!r.ok) throw new Error(r.status);
      wait.textContent = (await r.json()).answer.replace(/\*\*/g, '');
    } catch (e) { wait.textContent = box.dataset.failed; }
    wait.classList.remove('typing'); busy = false; log.scrollTop = wait.offsetTop - 60;
  }
  fab.addEventListener('click', function () { toggle(box.hidden); });
  document.getElementById('chatClose').addEventListener('click', function () { toggle(false); fab.focus(); });
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && !box.hidden) toggle(false); });
  form.addEventListener('submit', function (e) { e.preventDefault(); ask(input.value); });
  hints.addEventListener('click', function (e) { if (e.target.tagName === 'BUTTON') ask(e.target.textContent); });
  var mic = document.getElementById('chatMic'), SR = window.SpeechRecognition || window.webkitSpeechRecognition;
  if (SR) {
    mic.hidden = false;
    mic.addEventListener('click', function () {
      var r = new SR(); r.lang = ({ mr: 'mr-IN', hi: 'hi-IN', en: 'en-IN' })[document.documentElement.lang] || 'mr-IN';
      r.onresult = function (e) { input.value = e.results[0][0].transcript; input.focus(); };
      r.start();
    });
  }
})();
