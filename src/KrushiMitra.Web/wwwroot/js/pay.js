document.getElementById('paybtn').addEventListener('click', function () {
  var d = this.dataset, f = document.getElementById('payform');
  var rz = new Razorpay({ key: d.key, order_id: d.order, amount: d.amount, currency: 'INR', name: d.name, description: d.desc,
    handler: function (r) { f.razorpay_order_id.value = r.razorpay_order_id; f.razorpay_payment_id.value = r.razorpay_payment_id; f.razorpay_signature.value = r.razorpay_signature; f.submit(); } });
  rz.open();
});
