// live preview of the theme form; nothing is stored until Save
(function () {
  var form = document.getElementById('themeForm'); if (!form) return;
  var root = document.documentElement;
  function val(id) { return document.getElementById(id).value; }
  function lum(hex) {
    function part(i) { var v = parseInt(hex.substr(i, 2), 16) / 255; return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }
    return 0.2126 * part(1) + 0.7152 * part(3) + 0.0722 * part(5);
  }
  function on(hex) { return lum(hex) > 0.18 ? '#111111' : '#ffffff'; }
  function ratio(a, b) { var x = lum(a), y = lum(b); return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05); }
  var fonts = { default: '"Jakarta","Devanagari","Noto Sans Devanagari","Nirmala UI",system-ui,sans-serif', system: 'system-ui,"Segoe UI",Roboto,"Nirmala UI",sans-serif', serif: 'Georgia,"Noto Serif Devanagari","Times New Roman",serif', rounded: '"Baloo 2","Comic Sans MS","Noto Sans Devanagari","Nirmala UI",sans-serif' };

  function apply() {
    var v = { '--u-primary': val('Primary'), '--u-secondary': val('Secondary'), '--u-accent': val('Accent'), '--u-side1': val('Side1'), '--u-side2': val('Side2'), '--u-bg': val('Background'), '--u-card': val('Card'), '--u-text': val('Text'),
      '--u-onprimary': on(val('Primary')), '--u-onside': on(val('Side2')), '--u-font': fonts[val('Font')], '--u-scale': val('Scale') / 100, '--u-radius': val('Radius') + 'px',
      '--u-pad': ({ compact: 10, normal: 16, spacious: 24 })[val('Density')] + 'px' };
    Object.keys(v).forEach(function (k) { root.style.setProperty(k, v[k]); });
    root.setAttribute('data-custom', ''); root.removeAttribute('data-flip');
    root.setAttribute('data-theme', lum(val('Background')) < 0.18 ? 'dark' : 'light');
    root.setAttribute('data-menu', val('Menu'));
    root.toggleAttribute('data-still', document.getElementById('motionOff').checked);
    document.getElementById('scaleOut').textContent = val('Scale') + '%';
    document.getElementById('radiusOut').textContent = val('Radius');
    document.getElementById('lowContrast').hidden = ratio(val('Text'), val('Card')) >= 4.5 && ratio(val('Text'), val('Background')) >= 4.5;
  }
  form.addEventListener('input', apply);
  form.addEventListener('change', apply);
  document.querySelectorAll('.preset').forEach(function (b) {
    b.addEventListener('click', function () {
      ['Primary', 'Side1', 'Side2', 'Background', 'Card', 'Text', 'Secondary', 'Accent'].forEach(function (n) { document.getElementById(n).value = b.dataset[n.toLowerCase()]; });
      apply();
    });
  });
})();
