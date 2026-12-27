// Turns every <select data-search="..."> into a type-to-search box. The select stays in the form and holds the value.
(function () {
  document.querySelectorAll('select[data-search]').forEach(function (sel) {
    var box = document.createElement('div'), input = document.createElement('input'), list = document.createElement('div');
    box.className = 'combo' + (sel.classList.contains('med') ? ' med-box' : '');
    input.type = 'search'; input.autocomplete = 'off'; input.placeholder = sel.dataset.search;
    input.setAttribute('aria-label', sel.dataset.search);
    list.className = 'combo-list'; list.hidden = true;
    sel.parentNode.insertBefore(box, sel);
    box.appendChild(input); box.appendChild(list); box.appendChild(sel);
    sel.classList.add('combo-select');

    function chosen() { return sel.value ? sel.options[sel.selectedIndex].textContent.trim() : ''; }
    function pick(value) {
      sel.value = value; input.value = chosen(); list.hidden = true;
      sel.dispatchEvent(new Event('change', { bubbles: true }));
    }
    // every typed word must appear, so "iver inj" finds the ivermectin injection
    function show(query) {
      var words = query.toLowerCase().split(/\s+/).filter(Boolean), found = 0;
      list.textContent = '';
      Array.prototype.forEach.call(sel.options, function (o) {
        var text = o.textContent.trim();
        var haystack = (text + ' ' + (o.dataset.find || '')).toLowerCase(); // English type name works in any language
        if (!o.value || !words.every(function (w) { return haystack.indexOf(w) >= 0; })) return;
        var b = document.createElement('button');
        b.type = 'button'; b.textContent = text; b.dataset.value = o.value;
        list.appendChild(b); found++;
      });
      if (!found) { var none = document.createElement('div'); none.className = 'combo-none'; none.textContent = sel.dataset.none || '—'; list.appendChild(none); }
      list.hidden = false;
    }

    input.value = chosen();
    sel.addEventListener('change', function () { input.value = chosen(); });
    input.addEventListener('focus', function () { input.select(); show(''); });
    input.addEventListener('click', function () { if (list.hidden) show(''); });
    input.addEventListener('input', function () { if (!input.value) pick(''); show(input.value); });
    input.addEventListener('keydown', function (e) {
      if (e.key === 'Enter') { e.preventDefault(); var first = list.querySelector('button'); if (first && !list.hidden) pick(first.dataset.value); }
      if (e.key === 'Escape') { list.hidden = true; input.value = chosen(); }
    });
    // mousedown would blur the box before the click lands
    list.addEventListener('mousedown', function (e) { e.preventDefault(); });
    list.addEventListener('click', function (e) { var b = e.target.closest('button'); if (b) pick(b.dataset.value); });
    input.addEventListener('blur', function () { list.hidden = true; input.value = chosen(); });
  });

  // plain filter for a table of rows
  document.querySelectorAll('input[data-filter]').forEach(function (input) {
    var rows = document.querySelectorAll(input.dataset.filter);
    input.addEventListener('input', function () {
      var words = input.value.toLowerCase().split(/\s+/).filter(Boolean);
      rows.forEach(function (r) { r.hidden = !words.every(function (w) { return (r.textContent + ' ' + (r.dataset.find || '')).toLowerCase().indexOf(w) >= 0; }); });
    });
  });
})();
