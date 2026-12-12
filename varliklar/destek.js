/* Yamalık | Rehber sayfası
   1) Analitik başlangıcı (CSP satır içi script'e izin vermediği için dışarıda)
   2) TV algılama: <html class="tv"> (elle: ?tv=1 aç, ?tv=0 kapat)
   3) Arama kutusuna yazı girilince "Konular" gizlenir, sadece sonuçlar kalır; silinince geri gelir
   4) #soru-... bağlantısına gelince ilgili soruyu aç */
window.dataLayer = window.dataLayer || [];
function gtag() { window.dataLayer.push(arguments); }
gtag('js', new Date());

(function () {
  var q = location.search.match(/[?&]tv=(\d)/);
  var tv = q ? q[1] === '1' :
    /SmartTV|SMART-TV|Tizen|Web0S|webOS|NetCast|HbbTV|BRAVIA|AFTT|AFTM|AFTN|CrKey|GoogleTV|Android TV|Roku|VIDAA|NETTV|Viera|PhilipsTV/i.test(navigator.userAgent);
  if (tv) document.documentElement.className += ' tv';

  /* Arama yazılınca konular gizlenir, boşalınca geri gelir */
  function konular() {
    var inp = document.getElementById('destek-arama');
    var kon = document.querySelector('.destek-konular');
    if (!inp || !kon) return;
    kon.hidden = inp.value.replace(/\s+/g, '') !== '';
  }
  function qOnDoldur() {
    var inp = document.getElementById('destek-arama');
    var m = location.search.match(/[?&]q=([^&]*)/);
    if (inp && m && !inp.value) {
      try { inp.value = decodeURIComponent(m[1].replace(/\+/g, ' ')); } catch (e) {}
      if (inp.value && window.Event) inp.dispatchEvent(new Event('input', { bubbles: true }));
    }
  }
  document.addEventListener('input', function (e) { if (e.target && e.target.id === 'destek-arama') konular(); });
  document.addEventListener('search', function (e) { if (e.target && e.target.id === 'destek-arama') konular(); }, true);
  document.addEventListener('DOMContentLoaded', function () { qOnDoldur(); konular(); });
  window.addEventListener('load', konular);
  window.addEventListener('pageshow', konular);

  function ac() {
    var id = decodeURIComponent((location.hash || '').slice(1));
    if (!id) return;
    var el = document.getElementById(id);
    if (!el || el.tagName !== 'DETAILS') return;
    if (el.hidden) {
      var tum = document.querySelector('[data-filtre="tum"]');
      if (tum) tum.click();
    }
    el.open = true;
    if (el.scrollIntoView) el.scrollIntoView();
  }
  document.addEventListener('DOMContentLoaded', ac);
  window.addEventListener('hashchange', ac);
})();
