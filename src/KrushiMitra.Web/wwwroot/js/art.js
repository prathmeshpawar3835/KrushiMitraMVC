// Pictures beside names: crops, medicines, fertilisers, animals and the rest, so no list or empty box is bare.
// All pictures are our own drawings in /img/art; nothing is loaded from outside.
(function () {
  var main = document.getElementById('main');
  if (!main) return;
  var root = document.documentElement;
  var still = root.hasAttribute('data-still') ? '#still' : '';
  // a real photograph where we have a suitable one (credits: /img/photo/credits.html), else our drawing
  var photos = 'banana buffalo chilli compost cotton cow dap farm fodder goat grapes guava maize mango milk onion pomegranate pulses soil soybean sugarcane tomato tractor turmeric vegetables wheat'.split(' ');
  function url(n, big) { return photos.indexOf(n) < 0 ? '/img/art/' + n + '.svg' + still : '/img/photo/' + (big ? '' : 'small/') + n + '.jpg'; }

  // order matters: the more exact name comes first
  var words = [
    ['pomegranate', 'pomegranate|डाळिंब|अनार'], ['grapes', 'grapes|द्राक्ष|द्राक्षे|अंगूर'], ['sugarcane', 'sugarcane|ऊस|गन्ना'], ['onion', 'onion|कांदा|प्याज'],
    ['tomato', 'tomato|टोमॅटो|टमाटर'], ['cotton', 'cotton|कापूस|कपास'], ['soybean', 'soybean|सोयाबीन'], ['wheat', 'wheat|गहू|गेहूं'], ['rice', 'rice|paddy|भात|चावल|धान'],
    ['maize', 'maize|मका|मक्का'], ['banana', 'banana|केळी|केला'], ['mango', 'mango|आंबा'], ['guava', 'guava|पेरू|अमरूद'], ['chilli', 'chilli|मिरची|मिर्च'], ['turmeric', 'turmeric|हळद|हल्दी'],
    ['vegetables', 'vegetables|vegetable|भाजीपाला|सब्जियां'], ['pulses', 'pulses|कडधान्य|दलहन'],
    ['neem', 'neem|निंबोळी|नीम'], ['fungicide', 'sulphur|mancozeb|copper|carbendazim|hexaconazole|azoxystrobin|metalaxyl|trichoderma|pseudomonas|fungicide|बुरशीनाशक'],
    ['insecticide', 'imidacloprid|thiamethoxam|emamectin|chlorantraniliprole|cyhalothrin|spinosad|insecticide|कीटकनाशक|कीटनाशक'],
    ['compost', 'शेणखत|गांडूळ|compost|vermicompost'], ['urea', 'urea|युरिया|यूरिया'], ['dap', 'dap|डीएपी'], ['potash', 'potash|mop|पोटॅश|पोटाश'],
    ['npk', '10:26:26|12:32:16|19:19:19|0:52:34|13:0:45|npk'], ['micro', 'झिंक|बोरॉन|कॅल्शियम|मॅग्नेशियम|zinc|boron|calcium|magnesium'], ['fertilizer', 'ssp|सुपर|fertilizer|fertiliser|खत|खाद|उर्वरक'],
    ['feed', 'सरकी|पशुखाद्य|भुस्सा|मिनरल|cattle feed|cottonseed|bran|mineral|खली|चोकर'], ['fodder', 'चारा|मुरघास|fodder|silage|साइलेज'], ['seeds', 'seed|seeds|बियाणे|बीज'],
    ['buffalo', 'buffalo|म्हैस|मुऱ्हा|पंढरपुरी|भैंस|murrah|pandharpuri'], ['goat', 'goat|शेळी|बकरी'], ['cow', 'cow|गाय|गीर|साहिवाल|खिलार|होल्स्टीन|जर्सी|gir|sahiwal|jersey|holstein|khillar'],
    ['milk', 'milk|दूध'], ['tractor', 'tractor|ट्रॅक्टर|ट्रैक्टर|rotavator'], ['pump', 'sprayer|pump|पंप'], ['neem', 'oil'],
    ['medicine', 'injection|tablet|bolus|syrup|vaccine|इंजेक्शन|गोळी|लस|टीका'], ['spray', 'spray|pesticide|औषध|फवारणी|दवा']
  ].map(function (w) {
    // whole words only, in any script, so a short name is not found inside a longer one
    return [w[0], new RegExp('(^|[^\\p{L}\\p{M}\\p{N}])(' + w[1] + ')(?![\\p{L}\\p{M}\\p{N}])', 'iu')];
  });
  function find(text) {
    for (var i = 0; i < words.length; i++) if (words[i][1].test(text)) return words[i][0];
    return null;
  }

  // the picture that stands for each section of the application
  var pages = { farms: 'farm', crops: 'sprout', diary: 'book', spray: 'spray', fertilizer: 'fertilizer', irrigation: 'water', harvest: 'harvest', sales: 'money', inventory: 'seeds',
    finance: 'money', khata: 'book', loans: 'money', labour: 'worker', equipment: 'tractor', marketplace: 'harvest', market: 'vegetables', shops: 'shop', weather: 'weather',
    community: 'people', experts: 'people', documents: 'document', notifications: 'bell', reports: 'document', dairy: 'milk', mydairy: 'milk', vets: 'vet', vetwork: 'medicine',
    vetcare: 'vet', vetcalendar: 'calendar', visits: 'calendar', doctoraccounts: 'bill', quickbill: 'bill', trade: 'harvest', subscription: 'money', profile: 'worker',
    privacy: 'document', password: 'document', help: 'people', search: 'sprout', theme: 'farm', admin: 'people', records: 'document', assistant: 'sprout' };
  var moduleArt = { animals: 'cow', milk: 'milk', vet: 'vet', 'soil-tests': 'soil', 'water-tests': 'water', schemes: 'document', soil: 'soil', water: 'water' };
  var parts = location.pathname.toLowerCase().split('/').filter(Boolean);
  var section = parts[0] === 'm' ? parts[1] : parts[0];
  var pageArt = moduleArt[section] || pages[section] || (section ? 'sprout' : null);
  // in these sections every row is a thing that can be pictured, so an unknown name gets the section's picture
  var things = { inventory: 'seeds', shops: 'spray', vetwork: 'medicine', equipment: 'tractor', crops: 'sprout', m: 'cow', marketplace: 'harvest' }[parts[0]];

  function img(name, cls) {
    var i = document.createElement('img');
    i.alt = ''; i.className = cls; i.loading = 'lazy'; i.src = url(name, cls === 'emptyart'); i.width = cls === 'thumb' ? 44 : 120; i.height = i.width;
    return i;
  }

  var head = main.querySelector('.pagehead h1');
  if (head && pageArt) head.prepend(img(pageArt, 'pageart'));

  main.querySelectorAll('.empty').forEach(function (e) {
    var name = pageArt || 'sprout', old = e.querySelector('img, .big');
    if (old) old.replaceWith(img(name, 'emptyart'));
    else e.prepend(img(name, 'emptyart'));
  });

  main.querySelectorAll('tbody tr').forEach(function (row) {
    if (row.querySelector('th, .empty, img')) return;
    var cells = row.querySelectorAll('td'), cell = null, name = null;
    for (var i = 0; i < cells.length && !name; i++) {
      var t = cells[i].textContent.trim();
      if (t && t.length < 60 && !cells[i].querySelector('input, select, button, form') && (name = find(t))) cell = cells[i];
    }
    if (!name && things && cells.length > 1 && !cells[0].querySelector('input, select, button, form')) { name = things; cell = cells[0]; }
    if (name) cell.prepend(img(name, 'thumb'));
  });

  main.querySelectorAll('.card h3, .card > b, .card .quick > b, .person b, .kpi small').forEach(function (e) {
    if (e.querySelector('img') || e.closest('.empty, .kpi')) return;
    var t = e.textContent.trim(), name = t.length < 60 ? find(t) : null;
    if (name) e.prepend(img(name, 'thumb'));
  });

  // a large picture under a dropdown follows whatever is chosen in it
  main.querySelectorAll('select').forEach(function (s) {
    if (s.closest('table, .top, .medline, .med-box') || s.id === 'customer' || s.closest('.qform, #caseForm, .collect-big, .stockcard, .ratecard, #newStock, .content>form.quick, .duesform') || s.multiple) return;
    var known = Array.prototype.some.call(s.options, function (o) { return find(o.text); });
    if (!known) return;
    var pic = img('sprout', 'pickart');
    s.insertAdjacentElement('afterend', pic);
    function show() {
      var o = s.options[s.selectedIndex], name = o && o.value ? find(o.text) : null;
      pic.src = url(name || pageArt || 'sprout');
    }
    s.addEventListener('change', show); show();
  });
})();
