(function () {
  // farmer: quick amount buttons
  var amount = document.getElementById('Amount');
  document.querySelectorAll('[data-add]').forEach(function (b) {
    b.addEventListener('click', function () { var add = +b.dataset.add; amount.value = add ? (parseFloat(amount.value) || 0) + add : ''; });
  });

  // doctor: find the customer, show what is still owed, quick choices
  var form = document.getElementById('caseForm'); if (!form) return;
  function field(n) { return form.querySelector('[name=' + n + ']'); }
  var pick = document.getElementById('customer'), due = document.getElementById('oldDue');
  var options = pick ? Array.prototype.slice.call(pick.options, 1) : [];
  function digits(v) { return (v || '').replace(/\D/g, '').slice(-10); }
  function showDue(o) {
    var v = o ? parseFloat(o.dataset.due) || 0 : 0;
    due.hidden = v === 0;
    due.querySelector('b').textContent = '₹' + v.toLocaleString('en-IN');
  }
  function fill(o) {
    field('FarmerName').value = o.dataset.name; field('FarmerPhone').value = o.dataset.phone || ''; field('Village').value = o.dataset.village || '';
    showDue(o);
  }
  if (pick) pick.addEventListener('change', function () { if (pick.value) fill(pick.options[pick.selectedIndex]); else showDue(null); });
  // typing a known name or mobile number finds the same customer
  field('FarmerPhone').addEventListener('change', function () {
    var n = digits(this.value), o = n.length === 10 && options.find(function (x) { return digits(x.dataset.phone) === n; });
    if (o) fill(o);
  });
  field('FarmerName').addEventListener('change', function () {
    var n = this.value.trim().toLowerCase(), o = options.find(function (x) { return x.dataset.name.toLowerCase() === n; });
    if (o) fill(o); else showDue(null);
  });

  var paid = field('Paid'), full = false;
  function number(id) { return parseFloat((document.getElementById(id).textContent || '').replace(/[^\d.-]/g, '')) || 0; }
  function refresh() { form.dispatchEvent(new Event('input')); }
  form.addEventListener('click', function (e) {
    var b = e.target.closest('button[type=button]'); if (!b) return;
    if (b.dataset.fill) field(b.dataset.fill).value = b.textContent.trim();
    if (b.dataset.paid) { full = b.dataset.paid === 'all'; paid.value = full ? number('total') : 0; refresh(); }
  });
  function follow(e) { if (e.target === paid) full = false; else if (full && e.target !== form) { paid.value = number('total'); refresh(); } }
  form.addEventListener('input', follow); form.addEventListener('change', follow);
})();
