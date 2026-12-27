// Phone cameras make very large pictures: they are made smaller in the browser before they are sent.
document.addEventListener('change', async function (e) {
  var input = e.target;
  if (input.type !== 'file' || !/image/.test(input.accept || '') || !window.createImageBitmap || !window.DataTransfer) return;
  var out = new DataTransfer(), changed = false;
  for (var file of input.files) {
    if (!/^image\//.test(file.type) || file.size < 900000) { out.items.add(file); continue; }
    try {
      var img = await createImageBitmap(file), k = Math.min(1, 1600 / Math.max(img.width, img.height)), c = document.createElement('canvas');
      c.width = Math.round(img.width * k); c.height = Math.round(img.height * k);
      c.getContext('2d').drawImage(img, 0, 0, c.width, c.height);
      var blob = await new Promise(function (done) { c.toBlob(done, 'image/jpeg', 0.82); });
      out.items.add(new File([blob], file.name.replace(/\.\w+$/, '') + '.jpg', { type: 'image/jpeg' })); changed = true;
    } catch (x) { out.items.add(file); }
  }
  if (changed) input.files = out.files;
});
