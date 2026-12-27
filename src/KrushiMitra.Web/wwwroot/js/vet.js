(function () {
  var form = document.getElementById('caseForm'); if (!form) return;
  var lines = Array.prototype.slice.call(form.querySelectorAll('.medline'));
  function num(el) { return parseFloat(el && el.value) || 0; }
  function money(v) { return '₹' + (Math.round(v * 100) / 100).toLocaleString('en-IN'); }
  // shown to the vet only; the server works the amounts out again when saving
  function total() {
    var t = num(form.querySelector('[name=VisitFee]'));
    lines.forEach(function (l) { var a = num(l.querySelector('.qty')) * num(l.querySelector('.rate')); l.querySelector('.amt').textContent = money(a); if (l.querySelector('.med').value) t += a; });
    document.getElementById('total').textContent = money(t);
    document.getElementById('balance').textContent = money(t - num(form.querySelector('[name=Paid]')));
  }
  form.addEventListener('change', function (e) {
    if (e.target.classList.contains('med')) {
      var l = e.target.closest('.medline'), o = e.target.options[e.target.selectedIndex], rate = l.querySelector('.rate'), qty = l.querySelector('.qty');
      if (e.target.value && parseFloat(o.dataset.rate) > 0) rate.value = o.dataset.rate;
      if (e.target.value && !qty.value) qty.value = 1;
    }
    total();
  });
  form.addEventListener('input', total);
  document.getElementById('addLine').addEventListener('click', function () { var next = lines.find(function (l) { return l.hidden; }); if (next) next.hidden = false; });
  total();
})();
