// Dairy screens: live rate preview, offline queue, voice and QR entry at the counter, confirm, select all, print.
(function () {
  // ---- numbers as people say them: "साडे पाच", "आठ पॉइंट पाच", "दीड", "५.५" ----
  var WORDS = {};
  ['शून्य','एक','दोन','तीन','चार','पाच','सहा','सात','आठ','नऊ','दहा','अकरा','बारा','तेरा','चौदा','पंधरा','सोळा','सतरा','अठरा','एकोणीस','वीस','एकवीस','बावीस','तेवीस','चोवीस','पंचवीस','सव्वीस','सत्तावीस','अठ्ठावीस','एकोणतीस','तीस'].forEach(function (w, i) { WORDS[w] = i; });
  ['शून्य','एक','दो','तीन','चार','पांच','छह','सात','आठ','नौ','दस','ग्यारह','बारह','तेरह','चौदह','पंद्रह','सोलह','सत्रह','अठारह','उन्नीस','बीस','इक्कीस','बाईस','तेईस','चौबीस','पच्चीस','छब्बीस','सत्ताईस','अट्ठाईस','उनतीस','तीस'].forEach(function (w, i) { WORDS[w] = i; });
  ['zero','one','two','three','four','five','six','seven','eight','nine','ten'].forEach(function (w, i) { WORDS[w] = i; });
  var TENS = { 'चाळीस': 40, 'पन्नास': 50, 'साठ': 60, 'सत्तर': 70, 'ऐंशी': 80, 'नव्वद': 90, 'शंभर': 100, 'चालीस': 40, 'पचास': 50, 'अस्सी': 80, 'नब्बे': 90, 'सौ': 100, 'पाँच': 5, 'छे': 6, 'दोनशे': 200 };
  var FIXED = { 'दीड': 1.5, 'डेढ़': 1.5, 'डेढ': 1.5, 'अडीच': 2.5, 'ढाई': 2.5, 'अर्धा': 0.5, 'आधा': 0.5, 'पाऊण': 0.75, 'पौन': 0.75 };
  var SHIFT = { 'साडे': 0.5, 'साढ़े': 0.5, 'साढे': 0.5, 'सव्वा': 0.25, 'सवा': 0.25, 'पावणे': -0.25, 'पौने': -0.25 };
  var POINT = /^(पॉइंट|पॉईंट|पोइंट|पाइंट|दशांश|दशमलव|point|\.)$/i;
  function spokenNumbers(text) {
    var tokens = String(text).replace(/[०-९]/g, function (c) { return c.charCodeAt(0) - 0x966; }).replace(/,(?=\d)/g, '').replace(/(साडे|साढ़े|साढे|सव्वा|पावणे|पौने)(?=[^\s.,])/g, '$1 ')
      .replace(/(\d)(?=[^\d.\s])/g, '$1 ').replace(/([^\d.\s])(?=\d)/g, '$1 ').split(/[\s,;:!?]+/).filter(Boolean);
    var out = [], shift = 0, point = false;
    tokens.forEach(function (t) {
      var w = t.toLowerCase().replace(/\.$/, ''), v = /^\d+(\.\d+)?$/.test(w) ? parseFloat(w) : w in WORDS ? WORDS[w] : w in TENS ? TENS[w] : w in FIXED ? FIXED[w] : null;
      if (w in SHIFT) { shift = SHIFT[w]; return; }
      if (POINT.test(t)) { point = out.length > 0; return; }
      if (v === null) { if (shift > 0 && /^सव्वा$|^सवा$/.test(w)) out.push(1.25); return; }
      if (point) { var last = String(out.pop()); out.push(parseFloat(last + (last.indexOf('.') < 0 ? '.' : '') + String(v).replace('.', ''))); point = false; }
      else out.push(v + shift);
      shift = 0;
    });
    if (shift === 0.25) out.push(1.25); // "सव्वा" said on its own
    return out;
  }
  /** One spoken answer turned into the figure for one box, or null when it cannot be that. */
  function spokenFor(field, text) {
    var n = spokenNumbers(text);
    if (!n.length) return null;
    var v = n[0], quality = field === 'fat' || field === 'snf';
    if (quality && n.length === 2 && n[0] % 1 === 0 && n[1] % 1 === 0 && n[1] < 10) v = n[0] + n[1] / 10; // "आठ पाच"
    else if (quality && v > 15 && v <= 150 && v % 1 === 0) v = v / 10; // "पंचेचाळीस" heard as 45 means 4.5
    var max = { code: 999999, litres: 2000, fat: 15, snf: 15 }[field];
    if (!(v > 0) || v > max || (field === 'code' && v % 1 !== 0)) return null;
    return Math.round(v * 100) / 100;
  }
  if (typeof module === 'object') { module.exports = { numbers: spokenNumbers, value: spokenFor }; return; }

  document.querySelectorAll('form[data-confirm]').forEach(function (f) { f.addEventListener('submit', function (e) { if (!confirm(f.dataset.confirm)) e.preventDefault(); }); });
  function num(v) { return parseFloat(v) || 0; }
  function rate(base, fat, snf) { return Math.round(Math.max(0, base.rate + (fat - base.fat) * 10 * base.fatStep + (snf - base.snf) * 10 * base.snfStep) * 100 + 1e-7) / 100; }

  // ---- rate chart: one price to type, see at once what it pays ----
  document.querySelectorAll('.ratecard').forEach(function (card) {
    var el = card.elements, peek = card.querySelector('[data-peek]');
    function show() {
      var base = { rate: num(el.baseRate.value), fat: num(el.baseFat.value), snf: num(el.baseSnf.value), fatStep: num(el.fatStep.value), snfStep: num(el.snfStep.value) };
      peek.textContent = base.rate ? [0, 0.5, 1].map(function (d) { return 'Fat ' + (base.fat + d).toFixed(1) + ' = ₹' + rate(base, base.fat + d, base.snf).toFixed(2); }).join('  ·  ') : '';
    }
    card.querySelectorAll('[data-step]').forEach(function (b) { b.addEventListener('click', function () { el.baseRate.value = Math.max(0, num(el.baseRate.value) + num(b.dataset.step)).toFixed(2); show(); }); });
    card.addEventListener('input', show); show();
  });

  // ---- feed stock: ready names, and what a member will be charged ----
  document.querySelectorAll('#newStock [data-item]').forEach(function (b) { b.addEventListener('click', function () { var f = b.closest('form'); f.elements.name.value = b.dataset.item; f.elements.quantity.focus(); }); });
  document.querySelectorAll('form[data-give]').forEach(function (f) {
    f.addEventListener('input', function () { var q = num(f.elements.quantity.value); f.querySelector('[data-total]').textContent = q ? '₹' + (q * num(f.dataset.price)).toFixed(2) : ''; });
  });

  var all = document.querySelector('[data-check-all]');
  if (all) all.addEventListener('change', function () { document.querySelectorAll('input[name=ids]').forEach(function (c) { c.checked = all.checked; }); });
  if (document.body.hasAttribute('data-auto-print')) { // the receipt page stands alone, without site.js
    document.querySelectorAll('[data-print]').forEach(function (b) { b.addEventListener('click', function () { window.print(); }); });
    window.print();
  }

  var form = document.getElementById('collectForm');
  if (!form) return;
  var el = form.elements, lastBox = document.getElementById('lastEntry'), last = null;
  function baseFor(type) {
    var r = form.querySelector('#rateData [data-type="' + type + '"]'); if (!r) return null;
    var d = r.dataset; return { rate: num(d.rate), fat: num(d.fat), snf: num(d.snf), fatStep: num(d.fatstep), snfStep: num(d.snfstep) };
  }
  function preview() {
    var base = baseFor(el.milkType.value), out = document.getElementById('preview');
    if (!base || !num(el.litres.value) || !num(el.fat.value)) { out.textContent = base ? '' : form.dataset.norate; return; }
    var r = rate(base, num(el.fat.value), num(el.snf.value));
    out.textContent = '₹' + r.toFixed(2) + ' × ' + num(el.litres.value) + ' = ₹' + (r * num(el.litres.value)).toFixed(2);
  }
  function usualSnf() { var base = baseFor(el.milkType.value); if (base && !el.snf.dataset.typed) el.snf.value = base.snf; }
  function chosen() {
    var m = Array.prototype.find.call(form.querySelectorAll('#memberData i'), function (i) { return i.dataset.code === el.code.value.trim(); });
    var name = document.getElementById('memberName');
    name.textContent = m ? m.dataset.name : el.code.value.trim() ? form.dataset.nomember : '';
    name.className = m ? 'pos' : 'neg';
    last = m && m.dataset.litres ? m.dataset : null;
    lastBox.hidden = !last;
    if (last) lastBox.querySelector('span').textContent = last.litres + ' L · ' + last.fat + ' / ' + last.snf;
    if (m) { el.milkType.value = m.dataset.type; usualSnf(); }
    preview();
  }
  function pick(code) { el.code.value = code; chosen(); el.litres.focus(); }
  el.code.addEventListener('input', chosen);
  el.milkType.addEventListener('change', function () { usualSnf(); preview(); });
  el.snf.addEventListener('input', function () { el.snf.dataset.typed = '1'; });
  form.addEventListener('input', preview);
  lastBox.querySelector('button').addEventListener('click', function () { if (!last) return; el.litres.value = last.litres; el.fat.value = last.fat; el.snf.value = last.snf; el.snf.dataset.typed = '1'; preview(); });
  // Enter walks to the next box, so a whole entry needs no mouse
  ['code', 'litres', 'fat'].forEach(function (n, i) { el[n].addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); var next = el[['litres', 'fat', 'snf'][i]]; next.focus(); next.select(); } }); });
  document.querySelectorAll('[data-pick]').forEach(function (b) { b.addEventListener('click', function () { pick(b.dataset.pick); window.scrollTo(0, 0); }); });

  // ---- offline: entries wait on this phone and go up when the network returns ----
  var key = 'km-milk:' + form.dataset.owner, box = document.getElementById('offlineBox'), sending = false;
  function queue() { try { return JSON.parse(localStorage.getItem(key)) || []; } catch (e) { return []; } }
  function keep(q) { localStorage.setItem(key, JSON.stringify(q)); show(q); }
  function show(q) {
    box.hidden = !q.length;
    document.getElementById('offlineCount').textContent = q.length;
    var list = document.getElementById('offlineErrors'); list.textContent = '';
    q.forEach(function (item, i) {
      var row = document.createElement('div'), x = document.createElement('button');
      row.textContent = item.date + ' · ' + item.code + ' · ' + item.litres + ' L · ' + item.fat + ' / ' + item.snf + (item.error ? ' — ' + item.error : '') + ' ';
      x.type = 'button'; x.textContent = '✕'; x.addEventListener('click', function () { var now = queue(); now.splice(i, 1); keep(now); });
      row.appendChild(x); list.appendChild(row);
    });
  }
  function values() {
    var o = {}; ['code', 'date', 'shift', 'milkType', 'litres', 'fat', 'snf'].forEach(function (n) { o[n] = el[n].value; }); return o;
  }
  async function send() {
    if (sending || !navigator.onLine) return;
    sending = true;
    try {
      var items = queue(), left = [];
      for (var i = 0; i < items.length; i++) {
        var item = items[i], data = new FormData();
        ['code', 'date', 'shift', 'milkType', 'litres', 'fat', 'snf'].forEach(function (n) { data.append(n, item[n]); });
        data.append('__RequestVerificationToken', el.__RequestVerificationToken.value);
        try {
          var res = await fetch('/Dairy/Collect', { method: 'POST', body: data, headers: { 'X-Offline': '1' } });
          var answer = await res.json();
          if (!answer.ok) { item.error = answer.error; left.push(item); }
        } catch (e) { left.push(item); } // still offline, or signed out: try again later
      }
      // anything added while we were sending stays queued
      keep(left.concat(queue().slice(items.length)));
      if (items.length && !left.length) location.reload();
    } finally { sending = false; }
  }
  form.addEventListener('submit', function (e) {
    if (!navigator.onLine) {
      e.preventDefault();
      var q = queue(); q.push(values()); keep(q);
      el.code.value = el.litres.value = el.fat.value = ''; chosen(); el.code.focus();
      document.getElementById('preview').textContent = form.dataset.offline;
      return;
    }
    var b = form.querySelector('button.btn'); setTimeout(function () { b.disabled = true; }, 0); // one press, one entry
  });
  window.addEventListener('online', send);
  show(queue()); send();

  // ---- voice: it asks for one figure at a time; saying them all together also works ----
  var SR = window.SpeechRecognition || window.webkitSpeechRecognition, mic = document.getElementById('collectMic'), say = document.getElementById('voiceSay');
  if (!SR) say.textContent = form.dataset.nomic;
  else {
    var steps = ['code', 'litres', 'fat', 'snf'], step = 0, listening = false, rec = null, quiet = 0;
    mic.hidden = false;
    function prompt(extra) {
      steps.forEach(function (n) { el[n].classList.remove('listening'); });
      if (!listening) { say.textContent = extra || ''; mic.classList.remove('on'); return; }
      if (step < steps.length) el[steps[step]].classList.add('listening');
      say.textContent = (extra ? extra + ' — ' : '') + (step < steps.length ? form.dataset['ask' + steps[step]] : form.dataset.asksave);
      mic.classList.add('on');
    }
    function stopVoice(message) { listening = false; if (rec) { rec.onend = null; rec.abort(); rec = null; } prompt(message); }
    /** Returns false when nothing usable was said. */
    function heard(text) {
      var t = text.toLowerCase().trim();
      if (/^(जतन|सेव|सेव्ह|save|सहेज|सहेजें)/.test(t)) { stopVoice(''); form.requestSubmit(); return true; }
      if (/^(थांब|बंद|रुक|stop)/.test(t)) { stopVoice(''); return true; }
      if (/^(मागे|पुन्हा|चूक|पीछे|दोबारा|गलत|back)/.test(t)) { step = Math.max(0, step - 1); return true; }
      var all = spokenNumbers(t);
      if (step === 0 && all.length >= 3) { // the whole entry in one breath
        el.code.value = all[0]; chosen(); el.litres.value = all[1]; el.fat.value = all[2]; if (all[3]) { el.snf.value = all[3]; el.snf.dataset.typed = '1'; }
        preview(); step = steps.length; return true;
      }
      if (step >= steps.length) return false;
      var field = steps[step];
      if (field === 'snf' && !all.length && /^(हो|ठीक|बरोबर|पुढे|हाँ|आगे|ok|okay|yes|next)/.test(t)) { step++; return true; }
      var v = spokenFor(field, t); if (v === null) return false;
      el[field].value = v; if (field === 'snf') el.snf.dataset.typed = '1';
      if (field === 'code') { chosen(); if (last === null && document.getElementById('memberName').className === 'neg') return false; }
      preview(); step++; return true;
    }
    function listen() {
      rec = new SR(); rec.lang = ({ mr: 'mr-IN', hi: 'hi-IN', en: 'en-IN' })[document.documentElement.lang.slice(0, 2)] || 'mr-IN';
      rec.maxAlternatives = 5;
      var answered = false, note = '';
      rec.onresult = function (ev) {
        var list = Array.prototype.map.call(ev.results[ev.results.length - 1], function (a) { return a.transcript; });
        answered = true; quiet = 0;
        // the recogniser's later guesses are tried when its first one makes no sense for this box
        if (!list.some(heard)) note = form.dataset.say + ' (' + list[0] + ')';
      };
      rec.onerror = function (e) { if (e.error === 'not-allowed' || e.error === 'service-not-allowed') stopVoice(form.dataset.blocked); else if (e.error === 'network') stopVoice(form.dataset.neterr); };
      rec.onend = function () {
        if (!listening) return;
        if (!answered && ++quiet >= 4) { stopVoice(''); return; } // nobody is speaking
        prompt(note); listen();
      };
      try { rec.start(); } catch (e) { stopVoice(''); }
    }
    mic.addEventListener('click', function () {
      if (listening) { stopVoice(''); return; }
      step = !el.code.value ? 0 : !el.litres.value ? 1 : !el.fat.value ? 2 : 0;
      listening = true; quiet = 0; prompt(); listen();
    });
    form.addEventListener('submit', function () { if (listening) stopVoice(''); });
  }

  // ---- member card QR, where the browser can read codes ----
  var scan = document.getElementById('collectScan'), video = document.getElementById('scanView'), stream = null;
  function stop() { if (stream) stream.getTracks().forEach(function (t) { t.stop(); }); stream = null; video.hidden = true; }
  if ('BarcodeDetector' in window && navigator.mediaDevices) {
    scan.hidden = false;
    scan.addEventListener('click', async function () {
      if (stream) { stop(); return; }
      try { stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } }); } catch (e) { return; }
      video.srcObject = stream; video.hidden = false; await video.play();
      var detector = new BarcodeDetector({ formats: ['qr_code'] });
      (async function look() {
        if (!stream) return;
        var found = await detector.detect(video).catch(function () { return []; });
        var hit = found.map(function (f) { return /^KM-DAIRY:(\d+)$/.exec(f.rawValue); }).find(Boolean);
        if (hit) { stop(); pick(hit[1]); } else setTimeout(look, 250);
      })();
    });
  }
})();
