mergeInto(LibraryManager.library, {
  // Telefon eller nettbrett. ?mobil i adressen slår det på for utprøving.
  HytteErBeroring: function () {
    if (/[?&]mobil\b/.test(location.search)) return 1;
    var grov = window.matchMedia && matchMedia('(pointer: coarse)').matches;
    var telefon = /Android|iPhone|iPad|iPod/i.test(navigator.userAgent) || (/Macintosh/.test(navigator.userAgent) && navigator.maxTouchPoints > 1);
    return grov || telefon ? 1 : 0;
  },

  // Åpner bildevelgeren, krymper bildet og sender det tilbake som JPEG i base64. Tom tekst betyr avbrutt.
  HytteVelgBilde: function (objekt, maksB, maksH, maksByte) {
    var navn = UTF8ToString(objekt);
    function svar(t) { SendMessage(navn, 'BildeValgt', t); }
    var felt = document.createElement('input');
    felt.type = 'file';
    felt.accept = 'image/*';
    felt.style.display = 'none';
    document.body.appendChild(felt);
    felt.addEventListener('cancel', function () { felt.remove(); svar(''); });
    felt.addEventListener('change', function () {
      var fil = felt.files[0];
      felt.remove();
      if (!fil) { svar(''); return; }
      var adresse = URL.createObjectURL(fil), bilde = new Image();
      bilde.onerror = function () { URL.revokeObjectURL(adresse); svar('feil'); };
      bilde.onload = function () {
        var skala = Math.min(1, maksB / bilde.naturalWidth, maksH / bilde.naturalHeight);
        var lerret = document.createElement('canvas');
        lerret.width = Math.max(1, Math.round(bilde.naturalWidth * skala));
        lerret.height = Math.max(1, Math.round(bilde.naturalHeight * skala));
        var tegn = lerret.getContext('2d');
        tegn.fillStyle = '#fff';
        tegn.fillRect(0, 0, lerret.width, lerret.height);
        tegn.drawImage(bilde, 0, 0, lerret.width, lerret.height);
        URL.revokeObjectURL(adresse);
        var ut = '', kvalitet = [0.82, 0.65, 0.45];
        for (var i = 0; i < kvalitet.length; i++) {
          ut = lerret.toDataURL('image/jpeg', kvalitet[i]).split(',')[1] || '';
          if (ut.length * 0.75 <= maksByte) break;
        }
        svar(ut || 'feil');
      };
      bilde.src = adresse;
    });
    felt.click();
  },

  // Åpner filvelgeren og sender filen tilbake uendret i base64. Tom tekst betyr avbrutt.
  HytteVelgFil: function (objekt, typer, maksByte) {
    var navn = UTF8ToString(objekt);
    function svar(t) { SendMessage(navn, 'BildeValgt', t); }
    var felt = document.createElement('input');
    felt.type = 'file';
    felt.accept = UTF8ToString(typer);
    felt.style.display = 'none';
    document.body.appendChild(felt);
    felt.addEventListener('cancel', function () { felt.remove(); svar(''); });
    felt.addEventListener('change', function () {
      var fil = felt.files[0];
      felt.remove();
      if (!fil) { svar(''); return; }
      if (fil.size > maksByte) { svar('feil'); return; }
      var leser = new FileReader();
      leser.onerror = function () { svar('feil'); };
      leser.onload = function () { svar(String(leser.result).split(',')[1] || 'feil'); };
      leser.readAsDataURL(fil);
    });
    felt.click();
  },

  HytteLastNed: function (filnavn, innhold, type) {
    var a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([UTF8ToString(innhold)], { type: UTF8ToString(type) }));
    a.download = UTF8ToString(filnavn);
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(function () { URL.revokeObjectURL(a.href); }, 60000);
  }
});
