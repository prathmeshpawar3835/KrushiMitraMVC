(function () {
  var b = document.getElementById('mic'), t = document.getElementById('voicetext');
  var SR = window.SpeechRecognition || window.webkitSpeechRecognition;
  if (!b || !t || !SR) return;           // feature-detected: hidden when the browser lacks it
  b.hidden = false;
  b.addEventListener('click', function () {
    var r = new SR(); r.lang = ({ mr: 'mr-IN', hi: 'hi-IN', en: 'en-IN' })[document.documentElement.lang] || 'mr-IN';
    r.onresult = function (e) { t.value = e.results[0][0].transcript; };
    r.start();
  });
})();
