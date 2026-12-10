'use strict';

/*
 * Yamalik site script
 * All content comes from veriler/oyunlar.json and veriler/arama.json.
 * The JSON is treated as data only: nodes are built with textContent,
 * never with innerHTML, and local paths are validated before use.
 */
(function () {
  const KOK = document.body.dataset.kok || '';
  document.documentElement.classList.remove('no-js');
  let KOK_OVERRIDE = null;
  function kok() { return KOK_OVERRIDE === null ? KOK : KOK_OVERRIDE; }
  const DATA_URL = KOK + 'veriler/oyunlar.json';
  const INDEX_URL = KOK + 'veriler/arama.json';
  const BLOG_URL = KOK + 'veriler/blog.json';

  // Hareket azaltma tercihi: yumuşak kaydırma yerine anında atla.
  const azHareket = window.matchMedia
    ? window.matchMedia('(prefers-reduced-motion: reduce)')
    : null;
  function kaydirmaDavranisi() {
    return azHareket && azHareket.matches ? 'auto' : 'smooth';
  }

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = String(text);
    return node;
  }

  function clear(node) {
    while (node && node.firstChild) node.removeChild(node.firstChild);
  }

  // Görsel: WebP varsa <picture> ile sunulur, <img> yedeği JPEG kalır.
  // Boyutlar yalnızca statik HTML'de yazılı; burada CSS oranları geçerli.
  function picture(src, alt, className) {
    const img = el('img', className);
    img.src = src;
    img.alt = alt || '';
    img.loading = 'lazy';
    img.decoding = 'async';
    if (!/\.jpe?g$/i.test(src)) return img;
    const webp = src.replace(/\.jpe?g$/i, '.webp');
    const box = document.createElement('picture');
    const source = document.createElement('source');
    source.type = 'image/webp';
    source.srcset = webp;
    box.appendChild(source);
    box.appendChild(img);
    return box;
  }

  // Paket adındaki "(v1.0.4)" oyun uyumluluğunu gösteriyorsa (yama sürümü
  // değilse) adı temizle; uyumluluk ayrı etiketle gösterilir.
  function patchAd(game, patch) {
    let ad = String(patch.ad || patch.dosya || 'Yama');
    if (game && game.uyumluluk && game.uyumluluk.etiket) {
      ad = ad.replace(/\s*\(v[0-9][0-9.]*\)\s*$/, '');
    }
    return ad;
  }

  function safePath(value) {
    if (typeof value !== 'string') return '';
    const path = value.trim();
    if (!path) return '';
    if (/^[a-z][a-z0-9+.-]*:/i.test(path)) return '';
    if (path.startsWith('//') || path.startsWith('#')) return '';
    if (path.includes('..') || path.includes('\\') || path.includes('"') || path.includes("'")) return '';
    return path;
  }

  function trLower(value) {
    return String(value || '').toLocaleLowerCase('tr-TR');
  }

  // Arama için sadeleştirme: Türkçe harfleri ASCII karşılığına indirger.
  // Böylece "i have" ile "I Have", "siddet" ile "şiddet", "yapim" ile
  // "yapım" aynı sonucu verir. Yalnızca karşılaştırmada kullanılır.
  function aramaMetni(value) {
    return String(value || '')
      .toLocaleLowerCase('tr-TR')
      .replace(/[ıİi̇]/g, 'i')
      .replace(/ş/g, 's').replace(/ç/g, 'c').replace(/ğ/g, 'g')
      .replace(/ü/g, 'u').replace(/ö/g, 'o').replace(/â/g, 'a')
      .replace(/î/g, 'i').replace(/û/g, 'u')
      .normalize('NFD').replace(/[\u0300-\u036f]/g, '')
      .replace(/[^a-z0-9]+/g, ' ')
      .replace(/\s+/g, ' ')
      .trim();
  }

  // Sorgudaki her kelime metinde geçmeli. "ş/s", "ı/i" ve büyük/küçük
  // farkı yok sayılır; böylece "YAMA nasil" ile "yama nasıl" aynıdır.
  function aramaEslesir(metin, sorgu) {
    const parcalar = Array.isArray(sorgu) ? sorgu : aramaMetni(sorgu).split(' ').filter(Boolean);
    if (!parcalar.length) return true;
    const hedef = ' ' + aramaMetni(metin) + ' ';
    return parcalar.every(function (parca) { return hedef.indexOf(parca) !== -1; });
  }

  async function getJSON(url) {
    const response = await fetch(url, { cache: 'no-store' });
    if (!response.ok) throw new Error('HTTP ' + response.status);
    return response.json();
  }

  function safeUrl(value) {
    if (typeof value !== 'string') return '';
    const url = value.trim();
    if (/^https:\/\//i.test(url)) return url;
    return safePath(url);
  }

  // Bağlantı hedefi doğrulaması (XSS koruması).
  // Yalnızca http(s), mailto ve site içi göreli yollar kabul edilir;
  // javascript:, data:, vbscript: ve benzeri şemalar reddedilir.
  function safeHref(value) {
    if (typeof value !== 'string') return '';
    const href = value.trim();
    if (!href) return '';
    // HTML entity ile gizlenmiş şema denemelerini (java&#115;cript:) reddet.
    if (/(&(#|amp#))/i.test(href)) return '';
    if (/^(https?:\/\/|mailto:)/i.test(href)) return href;
    if (/^[a-z][a-z0-9+.-]*:/i.test(href)) return '';
    if (href.startsWith('//')) return '';
    if (/[\u0000-\u0020\\]/.test(href)) return '';
    return href;
  }

  function patchSlug(name) {
    return String(name || '')
      .toLowerCase()
      .replace(/\.[^.]+$/, '')
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '')
      .slice(0, 60)
      .replace(/-+$/g, '');
  }

  function detailHref(slug) {
    return kok() + 'oyun/' + encodeURIComponent(slug) + '/';
  }

  function downloadHref(gameSlug, patch) {
    const slug = (patch && patch.slug) || patchSlug(patch && patch.dosya);
    return kok() + 'indir/' + encodeURIComponent(gameSlug) + '/' + encodeURIComponent(slug) + '/';
  }

  function assetPath(value) {
    const path = safePath(value);
    return path ? kok() + path : '';
  }

  function coverOf(game) {
    const direct = assetPath(game.kapak);
    if (direct) return direct;
    if (Array.isArray(game.galeri)) {
      for (const item of game.galeri) {
        const path = assetPath(item);
        if (path) return path;
      }
    }
    return '';
  }

  // Minimal inline markdown: `code`, **bold** and [metin](@/yol/) bağlantıları.
  function appendInline(node, text) {
    const source = String(text === undefined || text === null ? '' : text);
    const re = /`([^`]+)`|\[([^\]]+)\]\(([^)]+)\)|\*\*([^*]+)\*\*/g;
    let last = 0;
    let match;
    while ((match = re.exec(source))) {
      if (match.index > last) node.appendChild(document.createTextNode(source.slice(last, match.index)));
      if (match[1] !== undefined) {
        node.appendChild(el('code', null, match[1]));
      } else if (match[2] !== undefined) {
        let href = match[3];
        if (href.indexOf('@/') === 0) href = KOK + href.slice(2);
        href = safeHref(href);
        if (!href) {
          // Geçersiz şema: bağlantıyı metin olarak göster, tıklanabilir yapma.
          node.appendChild(document.createTextNode(match[2]));
        } else {
          const a = el('a', null, match[2]);
          a.href = href;
          if (/^https?:\/\//i.test(href)) a.rel = 'noopener noreferrer';
          node.appendChild(a);
        }
      } else {
        node.appendChild(el('strong', null, match[4]));
      }
      last = re.lastIndex;
    }
    if (last < source.length) node.appendChild(document.createTextNode(source.slice(last)));
  }

  function richText(value, tag) {
    const node = el(tag || 'p');
    appendInline(node, value);
    return node;
  }

  // Blog gövdesi: "## ", "### ", "> " ve "- " önekleriyle başlık, not ve liste üretir.
  function richBlocks(values) {
    const fragment = document.createDocumentFragment();
    let list = null;
    function closeList() {
      if (list) { fragment.appendChild(list); list = null; }
    }
    (Array.isArray(values) ? values : []).forEach(function (raw) {
      const line = String(raw === undefined || raw === null ? '' : raw);
      if (line.indexOf('## ') === 0) {
        closeList();
        fragment.appendChild(el('h2', null, line.slice(3)));
      } else if (line.indexOf('### ') === 0) {
        closeList();
        fragment.appendChild(el('h3', null, line.slice(4)));
      } else if (line.indexOf('> ') === 0) {
        closeList();
        const note = el('p', 'not-kutusu');
        appendInline(note, line.slice(2));
        fragment.appendChild(note);
      } else if (line.indexOf('- ') === 0) {
        if (!list) list = el('ul');
        const item = el('li');
        appendInline(item, line.slice(2));
        list.appendChild(item);
      } else {
        closeList();
        fragment.appendChild(richText(line));
      }
    });
    closeList();
    return fragment;
  }

  function addTags(parent, values, limit, className) {
    const list = Array.isArray(values) ? values : [];
    list.slice(0, limit || list.length).forEach(function (value) {
      if (value === undefined || value === null || value === '') return;
      parent.appendChild(el('span', className || 'tag', value));
    });
  }

  function addStats(parent, values, limit) {
    const list = Array.isArray(values) ? values : [];
    const shown = list.slice(0, limit || list.length);
    if (!shown.length) return;
    const wrap = el('div', 'card-stats');
    shown.forEach(function (item) {
      if (!item) return;
      const stat = el('div', 'stat');
      stat.appendChild(el('b', null, item.deger));
      stat.appendChild(el('span', null, item.etiket));
      wrap.appendChild(stat);
    });
    if (wrap.childNodes.length) parent.appendChild(wrap);
  }

  // Kapsam verisinden (destek alanları) okunabilir çeviri durumu üretir.
  // Yalnızca mevcut veri kullanılır; uydurma bilgi eklenmez.
  function ceviriDurumu(game) {
    const d = destekOf(game);
    if (!d.fanYama) return '';
    const parts = [];
    if (d.fanArayuz) parts.push('arayüz');
    if (d.fanAltyazi) parts.push('altyazı');
    if (d.fanDublaj) parts.push('dublaj');
    if (!parts.length) return 'Türkçe yama';
    return 'Türkçe ' + parts.join(' + ');
  }

  // "YENİ" / "YENİ GÜNCELLEME" etiketi: son 7 güne bakılarak tarayıcıda
  // hesaplanır, böylece site yeniden üretilmeden de tarih güncel kalır.
  function yeniEtiketi(game) {
    function gunFarki(deger) {
      if (!deger) return null;
      const parca = String(deger).slice(0, 10).split('-');
      if (parca.length !== 3) return null;
      const tarih = new Date(Number(parca[0]), Number(parca[1]) - 1, Number(parca[2]));
      if (isNaN(tarih.getTime())) return null;
      const bugun = new Date();
      bugun.setHours(0, 0, 0, 0);
      return Math.round((bugun - tarih) / 86400000);
    }
    const guncel = gunFarki(game.guncelleme);
    const yayin = gunFarki(Array.isArray(game.yayin) ? game.yayin[0] : game.yayin);
    const guncelYeni = guncel !== null && guncel >= 0 && guncel <= 7;
    const yayinYeni = yayin !== null && yayin >= 0 && yayin <= 7;
    if (guncelYeni) return (yayinYeni && guncel === yayin) ? 'YENİ' : 'YENİ GÜNCELLEME';
    if (yayinYeni) return 'YENİ';
    return game.yeniEtiket || '';
  }

  function gameCard(game) {
    const card = el('article', 'game-card');
    const coverLink = el('a', 'card-cover');
    coverLink.href = detailHref(game.slug);

    const cover = coverOf(game);
    if (cover) {
      const bg = picture(cover, '', 'card-bg');
      bg.setAttribute('aria-hidden', 'true');
      coverLink.appendChild(bg);
      coverLink.appendChild(picture(cover, game.ad + ' kapak görseli', 'card-art'));
    }
    if (game.etiket) coverLink.appendChild(el('span', 'card-badge', game.etiket));
    card.appendChild(coverLink);

    const body = el('div', 'card-body');
    const title = el('h3', 'card-title');
    const titleLink = el('a', null, game.ad);
    titleLink.href = detailHref(game.slug);
    title.appendChild(titleLink);
    body.appendChild(title);

    const durum = ceviriDurumu(game);
    if (durum) body.appendChild(el('p', 'card-status', durum));

    const patches = Array.isArray(game.yamalar) ? game.yamalar : [];
    const meta = el('div', 'card-meta');
    const yeni = yeniEtiketi(game);
    if (yeni) meta.appendChild(el('span', 'yeni-etiket', yeni));
    // En fazla 3 etiket: paket sayısı etiketi varsa türlerden 2 tanesi gösterilir.
    addTags(meta, game.turler, patches.length > 1 ? 2 : 3);
    if (patches.length > 1) meta.appendChild(el('span', 'tag', patches.length + ' paket'));
    if (meta.childNodes.length) body.appendChild(meta);

    if (game.kisa) body.appendChild(el('p', 'card-desc', game.kisa));
    addStats(body, game.istatistikler, 2);

    const foot = el('div', 'card-foot');
    const detail = el('a', 'btn btn-ghost btn-sm', 'Detay');
    detail.href = detailHref(game.slug);
    foot.appendChild(detail);

    if (patches.length) {
      const download = el('a', 'btn btn-primary btn-sm', 'İndir');
      // Birden fazla paket varsa detay sayfasındaki paket listesine götür.
      download.href = patches.length > 1
        ? detailHref(game.slug) + '#indir'
        : downloadHref(game.slug, patches[0]);
      download.title = patches.length > 1
        ? patches.length + ' paket: ' + (patches[0].ad || 'Yama')
        : (patches[0].ad || 'Yamayı indir');
      foot.appendChild(download);
    }
    body.appendChild(foot);
    card.appendChild(body);
    return card;
  }

  function showState(container, title, message) {
    if (!container) return;
    clear(container);
    const box = el('div', 'state-box');
    box.appendChild(el('strong', null, title));
    if (message) box.appendChild(el('p', null, message));
    container.appendChild(box);
  }

  function paramSlug(value) {
    return String(value || '')
      .toLocaleLowerCase('tr-TR')
      .replace(/ı/g, 'i').replace(/ş/g, 's').replace(/ğ/g, 'g')
      .replace(/ü/g, 'u').replace(/ö/g, 'o').replace(/ç/g, 'c')
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '')
      .slice(0, 40)
      .replace(/-+$/g, '');
  }

  // Filtreler en fazla beş ana kategoride toplanır. Ayrıntılı tür etiketleri
  // kartlarda ve oyun sayfalarında olduğu gibi kalır; burada yalnızca ana
  // başlıklar kullanılır. Eşlenmeyen bir tür varsa oyun "Diğer" altına düşer.
  const ANA_KATEGORILER = ['Macera', 'Simülasyon', 'Korku', 'Bulmaca', 'Diğer'];
  const ANA_KATEGORI_ESLEME = {
    'Macera': 'Macera',
    'Puanla ve Tıkla': 'Macera',
    'Simülasyon': 'Simülasyon',
    'Yönetim': 'Simülasyon',
    'Artımlı': 'Simülasyon',
    'Korku': 'Korku',
    'Psikolojik Korku': 'Korku',
    'Hayatta Kalma': 'Korku',
    'Bulmaca': 'Bulmaca'
  };

  function mainCategories(game) {
    const list = [];
    (Array.isArray(game.turler) ? game.turler : []).forEach(function (label) {
      const main = ANA_KATEGORI_ESLEME[label];
      if (main && list.indexOf(main) === -1) list.push(main);
    });
    if (!list.length) list.push('Diğer');
    return list;
  }

  function categoryOrder(a, b) {
    const ia = ANA_KATEGORILER.indexOf(a);
    const ib = ANA_KATEGORILER.indexOf(b);
    if (ia !== -1 || ib !== -1) {
      return (ia === -1 ? ANA_KATEGORILER.length : ia) - (ib === -1 ? ANA_KATEGORILER.length : ib);
    }
    return a.localeCompare(b, 'tr');
  }

  function gameMatchesQuery(game, term) {
    if (!term) return true;
    const text = [game.ad, game.kisa, game.gelistirici].filter(Boolean).join(' ');
    return aramaEslesir(text, term);
  }

  function readQuery() {
    try {
      return new URLSearchParams(window.location.search);
    } catch (error) {
      return new URLSearchParams('');
    }
  }

  function writeQuery(key, value) {
    try {
      const url = new URL(window.location.href);
      if (value) url.searchParams.set(key, value);
      else url.searchParams.delete(key);
      window.history.replaceState(null, '', url);
    } catch (error) { /* yoksay */ }
  }

  // Builds a filter/sort toolbar. `state` is mutated and `onChange` is called.
  function buildFilterBar(container, config, state, onChange) {
    if (!container) return;
    clear(container);

    if (config.search) {
      const searchWrap = el('div', 'filter-search');
      const input = el('input');
      input.type = 'search';
      input.value = state.arama || '';
      input.placeholder = 'Oyun ara';
      input.setAttribute('aria-label', 'Oyun ara');
      input.addEventListener('input', function () {
        state.arama = input.value.trim();
        onChange();
      });
      searchWrap.appendChild(input);
      container.appendChild(searchWrap);
    }

    const chips = el('div', 'filter-chips');
    const all = el('button', 'chip', 'Tümü');
    all.type = 'button';
    if (!state.tur) all.classList.add('is-active');
    all.addEventListener('click', function () {
      state.tur = '';
      syncChips();
      onChange();
    });
    chips.appendChild(all);

    const chipBySlug = {};
    (config.turler || []).forEach(function (label) {
      const slug = paramSlug(label);
      if (!slug) return;
      const chip = el('button', 'chip', label);
      chip.type = 'button';
      chip.dataset.slug = slug;
      if (state.tur === slug) chip.classList.add('is-active');
      chip.addEventListener('click', function () {
        state.tur = state.tur === slug ? '' : slug;
        syncChips();
        onChange();
      });
      chipBySlug[slug] = chip;
      chips.appendChild(chip);
    });

    function syncChips() {
      all.classList.toggle('is-active', !state.tur);
      Object.keys(chipBySlug).forEach(function (slug) {
        chipBySlug[slug].classList.toggle('is-active', state.tur === slug);
      });
    }

    container.appendChild(chips);

    if (config.sort) {
      const select = el('select', 'filter-select');
      select.setAttribute('aria-label', 'Sıralama');
      [
        ['yeni', 'En yeni güncelleme'],
        ['eski', 'En eski güncelleme'],
        ['ad', 'Ada göre (A–Z)'],
        ['boyut', 'En büyük paket'],
        ['indirme', 'En çok indirilen']
      ].forEach(function (pair) {
        const opt = el('option', null, pair[1]);
        opt.value = pair[0];
        if ((state.sirala || 'yeni') === pair[0]) opt.selected = true;
        select.appendChild(opt);
      });
      select.addEventListener('change', function () {
        state.sirala = select.value;
        onChange();
      });
      container.appendChild(select);
    }
  }

  function sortGames(games, mode) {
    const list = games.slice();
    list.sort(function (a, b) {
      if (mode === 'ad') return a.ad.localeCompare(b.ad, 'tr');
      if (mode === 'eski') return String(a.guncelleme || '').localeCompare(String(b.guncelleme || ''));
      if (mode === 'boyut') return patchTotal(b) - patchTotal(a);
      if (mode === 'indirme') return downloadTotal(b) - downloadTotal(a);
      return String(b.guncelleme || '').localeCompare(String(a.guncelleme || ''));
    });
    return list;
  }

  function patchTotal(game) {
    return (Array.isArray(game.yamalar) ? game.yamalar : [])
      .reduce(function (sum, patch) { return sum + (Number(patch.bayt) || 0); }, 0);
  }

  function downloadTotal(game) {
    return (Array.isArray(game.yamalar) ? game.yamalar : [])
      .reduce(function (sum, patch) { return sum + (Number(patch.indirme) || 0); }, 0);
  }

  function gameHasTur(game, turSlug) {
    if (!turSlug) return true;
    return mainCategories(game).some(function (label) {
      return paramSlug(label) === turSlug;
    });
  }

  function renderFeature(games) {
    const feature = document.getElementById('feature');
    if (!feature || !games.length) return;
    const secili = feature.getAttribute('data-one-cikan') || '';
    const game = games.find(function (item) { return item.slug === secili; }) || games[0];

    const bg = assetPath((Array.isArray(game.galeri) && game.galeri[0]) || '') || coverOf(game);
    if (bg) {
      const img = document.getElementById('feature-img');
      if (img) {
        img.src = bg;
        img.hidden = false;
        img.alt = '';
      }
    }

    const now = document.getElementById('feature-now');
    if (now) {
      clear(now);
      now.appendChild(document.createTextNode('Öne çıkan: '));
      const link = el('a', null, game.ad);
      link.href = detailHref(game.slug);
      now.appendChild(link);
    }

    const pills = document.getElementById('feature-pills');
    if (pills) {
      clear(pills);
      addTags(pills, game.turler, 3, 'pill');
      const patches = Array.isArray(game.yamalar) ? game.yamalar : [];
      if (patches.length) pills.appendChild(el('span', 'pill', patches.length + ' indirme paketi'));
      pills.appendChild(el('span', 'pill', 'Ücretsiz'));
    }
  }

  async function initStore() {
    const list = document.getElementById('cardlist');
    const bar = document.getElementById('filter-bar');
    try {
      const data = await getJSON(DATA_URL);
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      if (!games.length) {
        showState(list, 'Henüz oyun eklenmedi', 'oyunlar klasörüne bir oyun klasörü ekleyip dizin-olustur.ps1 betiğini çalıştır.');
        return;
      }
      renderFeature(games);

      const query = readQuery();
      const turler = [];
      games.forEach(function (game) {
        mainCategories(game).forEach(function (label) {
          if (turler.indexOf(label) === -1) turler.push(label);
        });
      });
      turler.sort(categoryOrder);

      const state = {
        tur: paramSlug(query.get('tur') || ''),
        arama: query.get('q') || '',
        sirala: query.get('sirala') || 'yeni'
      };

      function render() {
        const visible = games.filter(function (game) {
          if (!gameHasTur(game, state.tur)) return false;
          if (!gameMatchesQuery(game, state.arama)) return false;
          return true;
        });
        clear(list);
        if (!visible.length) {
          showState(list, 'Bu filtreye uyan oyun yok', 'Başka bir kategori seç veya aramayı temizle.');
        } else {
          sortGames(visible, state.sirala).forEach(function (game) {
            list.appendChild(gameCard(game));
          });
        }
        writeQuery('tur', state.tur);
        writeQuery('q', state.arama);
        writeQuery('sirala', state.sirala === 'yeni' ? '' : state.sirala);
      }

      buildFilterBar(bar, { turler: turler, search: true, sort: true }, state, render);

      const pillGames = document.getElementById('pill-games');
      const pillPatches = document.getElementById('pill-patches');
      const totalPatches = games.reduce(function (sum, game) {
        return sum + (Array.isArray(game.yamalar) ? game.yamalar.length : 0);
      }, 0);
      if (pillGames) pillGames.textContent = games.length + ' oyun';
      if (pillPatches) pillPatches.textContent = totalPatches + ' indirme paketi';

      render();
    } catch (error) {
      showState(list, 'Veri yüklenemedi', 'veriler/oyunlar.json okunamadı. Dizin betiğini yeniden çalıştır.');
      console.error(error);
    }
  }

  function patchRow(game, patch) {
    const row = el('div', 'patch-row');
    const info = el('div');
    const name = el('h3', 'patch-name');
    name.appendChild(el('span', 'ext', patch.uzanti || 'dosya'));
    name.appendChild(document.createTextNode(patchAd(game, patch)));
    info.appendChild(name);
    if (patch.dosya) {
      const fileText = game.uyumluluk && game.uyumluluk.etiket ? patch.dosya + ' • ' + game.uyumluluk.etiket : patch.dosya;
      info.appendChild(el('p', 'patch-file', fileText));
    }
    if (patch.aciklama) info.appendChild(el('p', 'patch-desc', patch.aciklama));
    row.appendChild(info);

    const action = el('div', 'patch-action');
    action.appendChild(el('span', 'patch-size', patch.boyut || ''));
    const download = el('a', 'btn btn-primary btn-sm', 'İndir');
    download.href = downloadHref(game.slug, patch);
    download.setAttribute('aria-label', 'İndir: ' + patchAd(game, patch));
    action.appendChild(download);
    row.appendChild(action);
    return row;
  }

  async function initPatches() {
    const root = document.getElementById('patch-list');
    const bar = document.getElementById('filter-bar');
    try {
      const data = await getJSON(DATA_URL);
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      const withPatches = games.filter(function (game) {
        return Array.isArray(game.yamalar) && game.yamalar.length > 0;
      });
      if (!withPatches.length) {
        showState(root, 'Yama bulunamadı', 'Oyun klasörlerinin yamalar alt klasörüne dosya ekleyip dizin betiğini çalıştır.');
        return;
      }

      const query = readQuery();
      const turler = [];
      withPatches.forEach(function (game) {
        mainCategories(game).forEach(function (label) {
          if (turler.indexOf(label) === -1) turler.push(label);
        });
      });
      turler.sort(categoryOrder);

      const state = {
        tur: paramSlug(query.get('tur') || ''),
        arama: query.get('q') || '',
        sirala: query.get('sirala') || 'yeni'
      };

      function sortedPatches(game) {
        const list = game.yamalar.slice();
        list.sort(function (a, b) {
          if (state.sirala === 'ad') return String(a.ad || '').localeCompare(String(b.ad || ''), 'tr');
          if (state.sirala === 'boyut') return (Number(b.bayt) || 0) - (Number(a.bayt) || 0);
          if (state.sirala === 'indirme') return (Number(b.indirme) || 0) - (Number(a.indirme) || 0);
          if (state.sirala === 'eski') return (Number(a.bayt) || 0) - (Number(b.bayt) || 0);
          return 0;
        });
        return list;
      }

      function render() {
        clear(root);
        const filtered = withPatches.filter(function (game) {
          return gameHasTur(game, state.tur) && gameMatchesQuery(game, state.arama);
        });
        const ordered = sortGames(filtered, state.sirala);

        if (!ordered.length) {
          showState(root, 'Bu filtreye uyan yama yok', 'Başka bir kategori seç veya aramayı temizle.');
        }

        ordered.forEach(function (game) {
          const group = el('section', 'patch-group');
          const head = el('div', 'patch-group-head');
          const cover = coverOf(game);
          if (cover) {
            head.appendChild(picture(cover, game.ad + ' kapak görseli'));
          }
          const headText = el('div');
          const headTitle = el('h2');
          const headLink = el('a', null, game.ad);
          headLink.href = detailHref(game.slug);
          headTitle.appendChild(headLink);
          const yeni = yeniEtiketi(game);
          if (yeni) headTitle.appendChild(el('span', 'yeni-etiket', yeni));
          headText.appendChild(headTitle);
          const count = game.yamalar.length;
          const version = game.surum ? ' • v' + game.surum : '';
          headText.appendChild(el('p', null, count + ' indirme paketi • ' + (game.etiket || 'PC') + version));
          head.appendChild(headText);

          const detail = el('a', 'btn btn-ghost btn-sm to-detail', 'Oyun sayfası');
          detail.href = detailHref(game.slug);
          head.appendChild(detail);
          group.appendChild(head);

          sortedPatches(game).forEach(function (patch) {
            group.appendChild(patchRow(game, patch));
          });
          root.appendChild(group);
        });

        writeQuery('tur', state.tur);
        writeQuery('q', state.arama);
        writeQuery('sirala', state.sirala === 'yeni' ? '' : state.sirala);

        const total = ordered.reduce(function (sum, game) { return sum + game.yamalar.length; }, 0);
        const statGames = document.getElementById('stat-games');
        const statPatches = document.getElementById('stat-patches');
        if (statGames) statGames.textContent = ordered.length;
        if (statPatches) statPatches.textContent = total;
      }

      buildFilterBar(bar, { turler: turler, search: true, sort: true }, state, render);
      render();
    } catch (error) {
      showState(root, 'Veri yüklenemedi', 'veriler/oyunlar.json okunamadı. Dizin betiğini yeniden çalıştır.');
      console.error(error);
    }
  }

  function ensureLightbox() {
    let box = document.getElementById('lightbox');
    if (box) return box;
    box = el('div', 'lightbox');
    box.id = 'lightbox';
    box.hidden = true;
    box.setAttribute('role', 'dialog');
    box.setAttribute('aria-modal', 'true');
    box.setAttribute('aria-label', 'Galeri görseli');

    const close = el('button', 'lb-close', '×');
    close.type = 'button';
    close.setAttribute('aria-label', 'Kapat');
    const prev = el('button', 'lb-prev', '‹');
    prev.type = 'button';
    prev.setAttribute('aria-label', 'Önceki görsel');
    const next = el('button', 'lb-next', '›');
    next.type = 'button';
    next.setAttribute('aria-label', 'Sonraki görsel');
    const img = el('img');
    img.id = 'lb-img';
    img.alt = '';
    img.decoding = 'async';
    const box2 = document.createElement('picture');
    const source = document.createElement('source');
    source.type = 'image/webp';
    source.id = 'lb-source';
    box2.appendChild(source);
    box2.appendChild(img);
    const count = el('span', 'lb-count');
    count.id = 'lb-count';

    box.appendChild(close);
    box.appendChild(prev);
    box.appendChild(box2);
    box.appendChild(next);
    box.appendChild(count);
    document.body.appendChild(box);
    return box;
  }

  function setupGallery(gallery, images) {
    if (!gallery) return;
    clear(gallery);
    if (!images.length) {
      gallery.closest('.panel').hidden = true;
      return;
    }

    const box = ensureLightbox();
    const imgNode = box.querySelector('#lb-img');
    const sourceNode = box.querySelector('#lb-source');
    const countNode = box.querySelector('#lb-count');
    let index = 0;
    let lastFocus = null;

    function show(i) {
      index = (i + images.length) % images.length;
      const src = images[index];
      sourceNode.srcset = /\.jpe?g$/i.test(src) ? src.replace(/\.jpe?g$/i, '.webp') : '';
      imgNode.src = src;
      imgNode.alt = 'Galeri görseli ' + (index + 1);
      countNode.textContent = (index + 1) + ' / ' + images.length;
    }

    function open(i, trigger) {
      lastFocus = trigger || null;
      show(i);
      box.hidden = false;
      document.body.style.overflow = 'hidden';
      box.querySelector('.lb-close').focus();
    }

    function close() {
      box.hidden = true;
      document.body.style.overflow = '';
      if (lastFocus) lastFocus.focus();
    }

    box.querySelector('.lb-close').addEventListener('click', close);
    box.querySelector('.lb-prev').addEventListener('click', function () { show(index - 1); });
    box.querySelector('.lb-next').addEventListener('click', function () { show(index + 1); });
    box.addEventListener('click', function (event) {
      if (event.target === box) close();
    });
    document.addEventListener('keydown', function (event) {
      if (box.hidden) return;
      if (event.key === 'Escape') close();
      else if (event.key === 'ArrowLeft') show(index - 1);
      else if (event.key === 'ArrowRight') show(index + 1);
    });

    images.forEach(function (src, i) {
      const button = el('button');
      button.type = 'button';
      button.setAttribute('aria-label', 'Galeri görseli ' + (i + 1) + ' büyüt');
      button.setAttribute('aria-haspopup', 'dialog');
      button.appendChild(picture(src, ''));
      button.addEventListener('click', function () { open(i, button); });
      gallery.appendChild(button);
    });
  }

  function compatibilityPanel(game) {
    const info = game.uyumluluk;
    if (!info) return null;
    const panel = el('section', 'panel compat-panel');
    const head = el('h2');
    head.appendChild(document.createTextNode('Sürüm Uyumluluğu'));
    panel.appendChild(head);

    const list = el('dl', 'info-list');
    const rows = [
      ['Desteklenen oyun sürümü', info.surum],
      ['Test edilen platform', info.platform],
      ['Yama sürümü', game.surum ? 'v' + game.surum : ''],
      ['Son kontrol', info.kontrol]
    ];
    rows.forEach(function (row) {
      if (!row[1]) return;
      const line = el('div');
      line.appendChild(el('dt', null, row[0]));
      line.appendChild(el('dd', null, row[1]));
      list.appendChild(line);
    });
    panel.appendChild(list);

    if (info.uyari) panel.appendChild(el('p', 'compat-warn', info.uyari));
    return panel;
  }

  function relatedSection(games, current) {
    const tags = (Array.isArray(current.turler) ? current.turler : []).map(paramSlug).filter(Boolean);
    if (!tags.length) return null;
    const related = games.filter(function (game) {
      if (game.slug === current.slug) return false;
      return (Array.isArray(game.turler) ? game.turler : []).some(function (label) {
        return tags.indexOf(paramSlug(label)) !== -1;
      });
    }).slice(0, 3);
    if (!related.length) return null;

    const panel = el('section', 'panel');
    panel.appendChild(el('h2', null, 'Bunu da beğenebilirsin'));
    const grid = el('div', 'related-grid');
    related.forEach(function (game) {
      const card = el('a', 'related-card');
      card.href = detailHref(game.slug);
      const cover = coverOf(game);
      if (cover) {
        card.appendChild(picture(cover, ''));
      }
      const body = el('div', 'related-body');
      body.appendChild(el('strong', null, game.ad));
      const patchCount = Array.isArray(game.yamalar) ? game.yamalar.length : 0;
      body.appendChild(el('span', null, patchCount ? patchCount + ' yama paketi' : 'Yama hazırlanıyor'));
      card.appendChild(body);
      grid.appendChild(card);
    });
    panel.appendChild(grid);
    return panel;
  }

  // Fetches GitHub Releases asset download counts, cached for six hours.
  const COUNT_CACHE_KEY = 'yamalik-indirme-sayaci-v1';
  const COUNT_TTL = 6 * 60 * 60 * 1000;

  function readCountCache() {
    try {
      const raw = JSON.parse(localStorage.getItem(COUNT_CACHE_KEY) || '{}');
      return raw && typeof raw === 'object' ? raw : {};
    } catch (error) {
      return {};
    }
  }

  function writeCountCache(cache) {
    try {
      localStorage.setItem(COUNT_CACHE_KEY, JSON.stringify(cache));
    } catch (error) { /* depolama kapalı olabilir */ }
  }

  function githubReleaseTarget(url) {
    const match = /^https:\/\/github\.com\/([^/]+)\/([^/]+)\/releases\/download\/([^/]+)\/(.+)$/.exec(String(url || ''));
    if (!match) return null;
    return {
      owner: decodeURIComponent(match[1]),
      repo: decodeURIComponent(match[2]),
      tag: decodeURIComponent(match[3]),
      file: decodeURIComponent(match[4])
    };
  }

  async function fetchDownloadCount(patch) {
    const target = githubReleaseTarget(patch.yol);
    if (!target) return null;

    const cache = readCountCache();
    const key = target.owner + '/' + target.repo + '#' + target.tag;
    const entry = cache[key];
    const now = Date.now();
    if (entry && now - entry.t < COUNT_TTL) {
      const asset = entry.a && entry.a[target.file];
      return asset ? Number(asset) || 0 : null;
    }

    try {
      const response = await fetch(
        'https://api.github.com/repos/' + encodeURIComponent(target.owner) + '/' +
        encodeURIComponent(target.repo) + '/releases/tags/' + encodeURIComponent(target.tag),
        { headers: { Accept: 'application/vnd.github+json' } }
      );
      if (!response.ok) return null;
      const data = await response.json();
      const assets = {};
      (Array.isArray(data.assets) ? data.assets : []).forEach(function (asset) {
        if (asset && asset.name) assets[asset.name] = Number(asset.download_count) || 0;
      });
      cache[key] = { t: now, a: assets };
      writeCountCache(cache);
      return Object.prototype.hasOwnProperty.call(assets, target.file) ? assets[target.file] : null;
    } catch (error) {
      return null;
    }
  }

  function formatCount(value) {
    if (value === null || value === undefined) return '';
    return new Intl.NumberFormat('tr-TR').format(value) + ' indirme';
  }

  async function fillCounts(patch, targets) {
    const count = await fetchDownloadCount(patch);
    if (count === null) {
      targets.forEach(function (node) { if (node && node.parentNode) node.parentNode.removeChild(node); });
      return;
    }
    targets.forEach(function (node) {
      if (node) node.textContent = formatCount(count);
    });
  }

  function buildDetail(game, games) {
    const root = document.getElementById('detail-root');
    clear(root);

    const crumb = el('nav', 'breadcrumb');
    crumb.setAttribute('aria-label', 'Sayfa yolu');
    const home = el('a', null, 'Mağaza');
    home.href = KOK + 'index.html';
    crumb.appendChild(home);
    crumb.appendChild(el('span', 'sep', '/'));
    crumb.appendChild(el('span', null, game.ad));
    const crumbWrap = el('div', 'wrap');
    crumbWrap.appendChild(crumb);
    root.appendChild(crumbWrap);

    const hero = el('header', 'detail-hero');
    const cover = coverOf(game);
    // Kahraman görselleri düz <img>: .detail-hero .wrap bir flex kabı ve
    // <picture> orada fazladan boşluk üretiyor.
    if (cover) {
      const bg = el('img', 'detail-bg');
      bg.src = cover;
      bg.alt = '';
      bg.setAttribute('aria-hidden', 'true');
      hero.appendChild(bg);
    }
    const heroWrap = el('div', 'wrap');
    if (cover) {
      const img = el('img', 'detail-cover');
      img.src = cover;
      img.alt = game.ad + ' kapak görseli';
      heroWrap.appendChild(img);
    }
    const head = el('div', 'detail-head');
    head.appendChild(el('h1', null, game.ad));
    if (game.kisa) head.appendChild(el('p', null, game.kisa));
    if (game.etiket || game.surum || (Array.isArray(game.turler) && game.turler.length)) {
      const pills = el('div', 'pills');
      if (game.etiket) pills.appendChild(el('span', 'pill', game.etiket));
      if (game.surum) pills.appendChild(el('span', 'pill', 'Yama v' + game.surum));
      (game.turler || []).forEach(function (item) { pills.appendChild(el('span', 'pill', item)); });
      head.appendChild(pills);
    }
    heroWrap.appendChild(head);
    hero.appendChild(heroWrap);
    root.appendChild(hero);

    const layoutWrap = el('div', 'wrap');
    const layout = el('div', 'detail-layout');
    const main = el('div', 'detail-main');
    const aside = el('aside', 'detail-aside');

    if (Array.isArray(game.aciklama) && game.aciklama.length) {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'Oyun Hakkında'));
      game.aciklama.forEach(function (paragraph) { panel.appendChild(richText(paragraph)); });
      main.appendChild(panel);
    }

    const galleryImages = (Array.isArray(game.galeri) ? game.galeri : [])
      .map(assetPath)
      .filter(Boolean);
    if (galleryImages.length) {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'Galeri'));
      const gallery = el('div', 'gallery');
      gallery.id = 'gallery';
      panel.appendChild(gallery);
      main.appendChild(panel);
      setupGallery(gallery, galleryImages);
    }

    if (Array.isArray(game.ozellikler) && game.ozellikler.length) {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'Yama Kapsamı'));
      const list = el('ul', 'feature-list');
      game.ozellikler.forEach(function (item) { list.appendChild(el('li', null, item)); });
      panel.appendChild(list);
      main.appendChild(panel);
    }

    if (Array.isArray(game.kurulum) && game.kurulum.length) {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'Kurulum Adımları'));
      const steps = el('ol', 'steps');
      game.kurulum.forEach(function (step) { steps.appendChild(richText(step, 'li')); });
      panel.appendChild(steps);
      main.appendChild(panel);
    }

    if (Array.isArray(game.notlar) && game.notlar.length) {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'Notlar'));
      const list = el('ul', 'note-list');
      game.notlar.forEach(function (note) { list.appendChild(richText(note, 'li')); });
      panel.appendChild(list);
      main.appendChild(panel);
    }

    if (Array.isArray(game.degisiklikler) && game.degisiklikler.length) {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'Değişiklik Günlüğü'));
      const list = el('div', 'changelog');
      game.degisiklikler.forEach(function (entry) {
        if (!entry) return;
        const item = el('div', 'changelog-item');
        const entryHead = el('div', 'changelog-head');
        if (entry.surum) entryHead.appendChild(el('span', 'changelog-version', 'v' + entry.surum));
        if (entry.tarih) entryHead.appendChild(el('span', 'changelog-date', entry.tarih));
        item.appendChild(entryHead);
        if (Array.isArray(entry.maddeler) && entry.maddeler.length) {
          const ul = el('ul', 'changelog-list');
          entry.maddeler.forEach(function (madde) { ul.appendChild(richText(madde, 'li')); });
          item.appendChild(ul);
        }
        list.appendChild(item);
      });
      panel.appendChild(list);
      main.appendChild(panel);
    }

    addStats(main, game.istatistikler, 4);

    if (Array.isArray(game.ilgiliYazilar) && game.ilgiliYazilar.length) {
      const panel = el('section', 'panel ilgili-panel');
      panel.appendChild(el('h2', null, 'İlgili rehberler'));
      const list = el('ul', 'ilgili-list');
      game.ilgiliYazilar.forEach(function (yazi) {
        const item = el('li');
        const link = el('a', null, yazi.baslik);
        link.href = KOK + 'blog/' + encodeURIComponent(yazi.slug) + '/';
        item.appendChild(link);
        if (yazi.ozet) item.appendChild(el('span', null, yazi.ozet));
        list.appendChild(item);
      });
      panel.appendChild(list);
      main.appendChild(panel);
    }

    const compat = compatibilityPanel(game);
    if (compat) main.appendChild(compat);

    main.appendChild(turkceDestekPanel(game));

    if (Array.isArray(games) && games.length > 1) {
      const related = relatedSection(games, game);
      if (related) main.appendChild(related);
    }

    const info = el('section', 'panel');
    info.appendChild(el('h2', null, 'Bilgiler'));
    const infoList = el('dl', 'info-list');
    const rows = [
      ['Geliştirici', game.gelistirici],
      ['Çıkış', game.cikis],
      ['Platform', game.etiket],
      ['Yama sürümü', game.surum ? 'v' + game.surum : ''],
      ['Güncelleme', game.guncelleme]
    ];
    rows.forEach(function (row) {
      if (!row[1]) return;
      const line = el('div');
      line.appendChild(el('dt', null, row[0]));
      line.appendChild(el('dd', null, row[1]));
      infoList.appendChild(line);
    });
    info.appendChild(infoList);
    aside.appendChild(info);

    const patches = Array.isArray(game.yamalar) ? game.yamalar : [];
    if (patches.length) {
      const sticky = el('div', 'indir-yapiskan');
      const downloads = el('div', 'dl-list');
      downloads.id = 'indir';
      patches.forEach(function (patch) {
        const card = el('div', 'download-card');
        card.appendChild(el('h3', null, patchAd(game, patch)));
        const uyumEtiket = game.uyumluluk && game.uyumluluk.etiket ? game.uyumluluk.etiket : '';
        const metaText = [patch.dosya, patch.boyut, uyumEtiket].filter(Boolean).join(' • ');
        card.appendChild(el('p', 'meta', metaText));
        if (patch.aciklama) card.appendChild(el('p', null, patch.aciklama));
        const count = el('p', 'meta download-count');
        card.appendChild(count);
        fillCounts(patch, [count]);
        const download = el('a', 'btn btn-primary', 'İndir');
        download.href = downloadHref(game.slug, patch);
        download.title = patchAd(game, patch) || 'Yamayı indir';
        card.appendChild(download);
        downloads.appendChild(card);
      });
      sticky.appendChild(downloads);
      aside.appendChild(sticky);
    } else {
      const panel = el('section', 'panel');
      panel.appendChild(el('h2', null, 'İndirme'));
      panel.appendChild(el('p', null, 'Bu oyun için henüz indirilebilir bir paket eklenmedi.'));
      aside.appendChild(panel);
    }

    const legal = el('div', 'legal-note');
    legal.appendChild(el('strong', null, 'Yasal not'));
    legal.appendChild(document.createTextNode(' Bu indirmeler oyunun tam sürümünü içermez; yalnızca yama dosyalarını içerir. Oyunu ayrıca satın almanız gerekir.'));
    aside.appendChild(legal);

    layout.appendChild(main);
    layout.appendChild(aside);
    layoutWrap.appendChild(layout);
    root.appendChild(layoutWrap);

    document.title = game.ad + ' — Türkçe Yama | Yamalık';
    const meta = document.querySelector('meta[name="description"]');
    if (meta) meta.setAttribute('content', game.ad + ' için Türkçe yama: ' + (game.kisa || 'indirme ve kurulum bilgileri.'));
  }

  async function initDetail() {
    const root = document.getElementById('detail-root');
    const querySlug = new URLSearchParams(window.location.search).get('oyun') || '';
    const inlineSlug = document.body.dataset.oyun || '';

    // Old style detay.html?oyun=<slug> links are forwarded to the clean URL.
    if (!inlineSlug && /^[a-z0-9][a-z0-9-]{0,59}$/.test(querySlug)) {
      window.location.replace(KOK + 'oyun/' + encodeURIComponent(querySlug) + '/');
      return;
    }

    const slug = inlineSlug || querySlug;

    if (!/^[a-z0-9][a-z0-9-]{0,59}$/.test(slug)) {
      showState(root, 'Geçersiz oyun adresi', 'Mağazadan bir oyun seçerek detay sayfasını aç.');
      return;
    }

    try {
      const data = await getJSON(DATA_URL);
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      const game = games.find(function (item) { return item.slug === slug; });
      if (!game) {
        showState(root, 'Oyun bulunamadı', 'Bu adrese ait bir oyun klasörü yok. Mağazaya dönüp tekrar dene.');
        return;
      }
      buildDetail(game, games);
    } catch (error) {
      showState(root, 'Veri yüklenemedi', 'veriler/oyunlar.json okunamadı. Dizin betiğini yeniden çalıştır.');
      console.error(error);
    }
  }

  function resultCard(record) {
    const tip = record.tur || 'oyun';
    const href = tip === 'oyun'
      ? detailHref(record.slug)
      : kok() + safeHref(record.href);
    const row = el('article', 'search-result');

    const coverLink = el('a', 'search-result-cover');
    coverLink.href = href;
    coverLink.setAttribute('aria-hidden', 'true');
    coverLink.tabIndex = -1;
    const cover = assetPath(record.kapak);
    if (cover) {
      coverLink.appendChild(picture(cover, ''));
    }
    if (cover) row.appendChild(coverLink);

    const body = el('div', 'search-result-body');
    const title = el('h3', 'search-result-title');
    const link = el('a', null, record.ad);
    link.href = href;
    title.appendChild(link);
    body.appendChild(title);

    const label = tip === 'blog' ? 'Blog yazısı' : (tip === 'destek' ? 'Destek' : 'Türkçe yama');
    const sub = el('p', 'search-result-sub', label);
    if (record.kisa) {
      sub.appendChild(el('span', 'search-result-desc', ' · ' + record.kisa));
    }
    body.appendChild(sub);

    row.appendChild(body);
    return row;
  }

  function destekOf(game) {
    const d = game.destek || {};
    const hasFan = d.fanYama !== undefined
      ? !!d.fanYama
      : (Array.isArray(game.yamalar) && game.yamalar.length > 0);
    return {
      arayuz: d.arayuz || 'İngilizce',
      altyazi: d.altyazi || 'İngilizce',
      dublaj: d.dublaj || 'İngilizce',
      fanYama: hasFan,
      fanArayuz: d.fanArayuz !== undefined ? !!d.fanArayuz : hasFan,
      fanAltyazi: d.fanAltyazi !== undefined ? !!d.fanAltyazi : hasFan,
      fanDublaj: d.fanDublaj !== undefined ? !!d.fanDublaj : false
    };
  }

  function dilEtiket(value) {
    const text = String(value || 'İngilizce');
    const cls = trLower(text).indexOf('türk') !== -1 ? 'tr' : (text ? 'en' : 'yok');
    return el('span', 'dil-etiket ' + cls, text);
  }

  async function initDestek() {
    const list = document.getElementById('destek-liste');
    if (!list) return;
    const form = document.getElementById('destek-arama-form');
    const input = document.getElementById('destek-arama');
    const meta = document.getElementById('destek-meta');
    const empty = document.getElementById('destek-bos');
    const chips = Array.prototype.slice.call(document.querySelectorAll('.destek-filtre button'));
    const items = Array.prototype.slice.call(list.querySelectorAll('details'));
    const total = items.length;
    let kategori = 'tum';

    function apply() {
      const term = aramaMetni(input ? input.value.trim() : '');
      let shown = 0;
      items.forEach(function (item) {
        const metin = item.getAttribute('data-arama') || item.textContent;
        const kat = item.getAttribute('data-kategori') || '';
        const okKategori = kategori === 'tum' || kat === kategori;
        const okTerm = !term || aramaEslesir(metin, input ? input.value : '');
        const ok = okKategori && okTerm;
        item.hidden = !ok;
        if (!ok) item.open = false;
        if (ok) shown++;
      });

      chips.forEach(function (chip) {
        chip.classList.toggle('aktif', chip.getAttribute('data-filtre') === kategori);
      });
      if (meta) meta.textContent = shown + ' / ' + total + ' soru';
      if (empty) empty.hidden = shown > 0;
      list.hidden = shown === 0;

      if (form) {
        const url = new URL(window.location.href);
        if (input && input.value.trim()) url.searchParams.set('q', input.value.trim());
        else url.searchParams.delete('q');
        window.history.replaceState(null, '', url);
      }
    }

    chips.forEach(function (chip) {
      chip.addEventListener('click', function () {
        kategori = chip.getAttribute('data-filtre') || 'tum';
        apply();
      });
    });

    if (input) {
      const initial = new URLSearchParams(window.location.search).get('q') || '';
      if (initial) input.value = initial;
      input.addEventListener('input', apply);
    }
    if (form) {
      form.addEventListener('submit', function (event) {
        event.preventDefault();
        apply();
      });
    }
    apply();
  }

  function turkceDestekPanel(game) {
    const d = destekOf(game);
    const panel = el('section', 'panel destek-panel');
    panel.appendChild(el('h2', null, 'Türkçe Destek Durumu'));

    const table = el('table', 'destek-tablo');
    const caption = el('caption', 'sr-only', 'Oyunun Türkçe destek durumu');
    table.appendChild(caption);
    const thead = el('thead');
    const headRow = el('tr');
    headRow.appendChild(el('th', null, 'Bileşen'));
    headRow.appendChild(el('th', null, 'Durum'));
    thead.appendChild(headRow);
    table.appendChild(thead);

    const tbody = el('tbody');
    [['Arayüz', d.arayuz], ['Altyazı', d.altyazi], ['Dublaj', d.dublaj]].forEach(function (row) {
      const tr = el('tr');
      tr.appendChild(el('th', null, row[0]));
      const td = el('td');
      td.appendChild(dilEtiket(row[1]));
      tr.appendChild(td);
      tbody.appendChild(tr);
    });
    const fanTr = el('tr');
    fanTr.appendChild(el('th', null, 'Fan yama'));
    const fanTd = el('td');
    fanTd.appendChild(el('span', 'fan-durum ' + (d.fanYama ? 'var' : 'yok'), d.fanYama ? 'Var' : 'Yok'));
    fanTr.appendChild(fanTd);
    tbody.appendChild(fanTr);
    table.appendChild(tbody);
    panel.appendChild(table);

    if (d.fanYama) {
      const scope = el('p', 'compat-warn');
      const items = [];
      if (d.fanArayuz) items.push('arayüz');
      if (d.fanAltyazi) items.push('altyazı');
      if (d.fanDublaj) items.push('dublaj');
      scope.textContent = 'Yama kapsamı: ' + (items.length ? items.join(', ') : 'belirtilmedi') + '.';
      panel.appendChild(scope);
    }
    return panel;
  }

  async function initSearch() {
    const form = document.getElementById('search-form');
    const input = document.getElementById('search-q');
    const list = document.getElementById('search-results');
    const meta = document.getElementById('result-meta');
    if (!form || !input || !list) return;

    let records = [];
    try {
      const data = await getJSON(INDEX_URL);
      records = Array.isArray(data.kayitlar) ? data.kayitlar : [];
    } catch (error) {
      showState(list, 'Arama dizini yüklenemedi', 'veriler/arama.json okunamadı. Dizin betiğini yeniden çalıştır.');
      console.error(error);
      return;
    }

    const initial = new URLSearchParams(window.location.search).get('q') || '';
    input.value = initial;
    const chips = Array.prototype.slice.call(document.querySelectorAll('#search-tipleri button'));
    let tip = 'tum';

    function run(updateUrl) {
      const yazilan = input.value.trim();
      const term = aramaMetni(yazilan);
      const matches = records.filter(function (record) {
        const tur = record.tur || 'oyun';
        if (tip !== 'tum' && tur !== tip) return false;
        if (!term) return true;
        return aramaEslesir((record.metin || '') + ' ' + (record.ad || ''), yazilan);
      });

      chips.forEach(function (chip) {
        chip.classList.toggle('aktif', chip.getAttribute('data-tip') === tip);
      });
      clear(list);
      matches.forEach(function (record) { list.appendChild(resultCard(record)); });

      if (meta) {
        if (!records.length) meta.textContent = 'Arama dizininde kayıt yok.';
        else if (!term) meta.textContent = matches.length + ' kayıt listeleniyor. Aramak için yazmaya başla.';
        else meta.textContent = matches.length + ' sonuç: “' + yazilan + '”';
      }

      if (!matches.length) {
        showState(
          list,
          'Sonuç bulunamadı',
          '“' + yazilan + '” için eşleşme yok. Yazımı kısaltmayı, Türkçe karakterleri atlamayı ' +
          '(ş→s, ı→i) veya farklı bir oyun adı, tür ya da blog başlığı denemeyi dene.'
        );
      }

      if (updateUrl) {
        const url = new URL(window.location.href);
        if (input.value.trim()) url.searchParams.set('q', input.value.trim());
        else url.searchParams.delete('q');
        window.history.replaceState(null, '', url);
      }
    }

    chips.forEach(function (chip) {
      chip.addEventListener('click', function () {
        tip = chip.getAttribute('data-tip') || 'tum';
        run(true);
      });
    });

    form.addEventListener('submit', function (event) {
      event.preventDefault();
      run(true);
    });
    input.addEventListener('input', function () { run(false); });
    run(false);
  }

  function makeToken() {
    try {
      return crypto.randomUUID().replace(/-/g, '').slice(0, 10).toUpperCase();
    } catch (error) {
      return Math.random().toString(36).slice(2, 12).toUpperCase();
    }
  }

  function stampName(name, token) {
    const clean = String(name || 'yama');
    const dot = clean.lastIndexOf('.');
    if (dot > 0) return clean.slice(0, dot) + '-' + token + clean.slice(dot);
    return clean + '-' + token;
  }

  function logDownload(record) {
    try {
      const key = 'yamalik-indirmeler';
      const list = JSON.parse(localStorage.getItem(key) || '[]');
      list.push(record);
      localStorage.setItem(key, JSON.stringify(list.slice(-100)));
    } catch (error) { /* depolama kapalı olabilir */ }
    if (typeof window.YAMALIK_ANALITIK === 'function') {
      try { window.YAMALIK_ANALITIK(record); } catch (error) { /* yoksay */ }
    }
  }

  function factList(target, rows) {
    clear(target);
    rows.forEach(function (row) {
      if (!row[1]) return;
      const line = el('div');
      line.appendChild(el('dt', null, row[0]));
      line.appendChild(el('dd', null, row[1]));
      target.appendChild(line);
    });
  }

  async function digestHex(input) {
    const buffer = await input.arrayBuffer();
    const hash = await crypto.subtle.digest('SHA-256', buffer);
    return Array.from(new Uint8Array(hash))
      .map(function (byte) { return byte.toString(16).padStart(2, '0'); })
      .join('');
  }

  // Bu sayfadan yapılan son indirme; dosya seçmeden doğrulamak için bellekte tutulur.
  let sonIndirme = null;

  function hashPanel(patch) {
    const panel = el('details', 'panel hash-panel');
    const summary = el('summary', 'hash-ozet');
    summary.appendChild(el('h2', null, 'Dosya Doğrulama'));
    summary.appendChild(el('span', 'hash-ozet-not', 'SHA-256'));
    panel.appendChild(summary);
    panel.appendChild(el('p', 'hash-giris', 'İndirdiğin dosyanın bozulmadığını veya değiştirilmediğini kontrol edebilirsin. Tarayıcı SHA-256 özetini hesaplar ve sunucudaki değerle karşılaştırır. Hesaplama bilgisayarında yapılır, dosya hiçbir yere yüklenmez.'));

    if (patch.sha256) {
      const row = el('div', 'hash-row');
      const code = el('code', 'hash-value', patch.sha256);
      const copy = el('button', 'btn btn-ghost btn-sm', 'Kopyala');
      copy.type = 'button';
      copy.addEventListener('click', async function () {
        try {
          await navigator.clipboard.writeText(patch.sha256);
          copy.textContent = 'Kopyalandı ✓';
          setTimeout(function () { copy.textContent = 'Kopyala'; }, 1600);
        } catch (error) {
          copy.textContent = 'Kopyalanamadı';
        }
      });
      row.appendChild(code);
      row.appendChild(copy);
      panel.appendChild(row);
    }

    const out = el('p', 'hash-result');

    async function dogrula(file, kaynak) {
      if (!file) return;
      if (!window.crypto || !crypto.subtle) {
        out.textContent = 'Bu tarayıcı SHA-256 hesaplamasını desteklemiyor; özeti elle karşılaştır.';
        out.className = 'hash-result is-warn';
        return;
      }
      out.textContent = 'Hesaplanıyor…';
      out.className = 'hash-result';
      try {
        const hex = await digestHex(file);
        if (!patch.sha256) {
          out.textContent = 'Dosya özeti: ' + hex + ' (karşılaştırılacak kayıtlı özet yok)';
          out.className = 'hash-result is-warn';
        } else if (hex.toLowerCase() === String(patch.sha256).toLowerCase()) {
          out.textContent = '✓ Eşleşti — ' + (kaynak || 'dosya') + ' sunucudaki kayıtla aynı.';
          out.className = 'hash-result is-ok';
        } else {
          out.textContent = '✗ Eşleşmedi — dosyayı yeniden indir. Hesaplanan: ' + hex;
          out.className = 'hash-result is-bad';
        }
      } catch (error) {
        out.textContent = 'Dosya okunamadı: ' + error.message;
        out.className = 'hash-result is-bad';
      }
    }

    // Birincil yol: dosya seçmeden, bu sayfadan yapılan son indirmeyi doğrula.
    const sonBtn = el('button', 'btn btn-primary btn-sm hash-last', 'Son indirilen dosyayı doğrula');
    sonBtn.type = 'button';
    sonBtn.addEventListener('click', function () {
      if (!sonIndirme || !sonIndirme.blob) {
        out.textContent = 'Bu sayfadan henüz indirme yapılmadı. Önce “İndir” düğmesine bas, sonra bu düğmeye tekrar dokun.';
        out.className = 'hash-result is-warn';
        return;
      }
      dogrula(sonIndirme.blob, 'son indirilen dosya');
    });
    const sonRow = el('div', 'hash-last-row');
    sonRow.appendChild(sonBtn);
    sonRow.appendChild(el('span', 'hash-last-not', 'Dosya seçmene gerek yok'));
    panel.appendChild(sonRow);

    // Yedek yol: başka bir yerden indirilen dosyayı elle seç.
    const detay = el('details', 'hash-pick-detay');
    detay.appendChild(el('summary', null, 'Başka bir dosyayı seçerek doğrula'));
    const pick = el('label', 'hash-pick');
    const input = el('input');
    input.type = 'file';
    input.addEventListener('change', function () {
      dogrula(input.files && input.files[0], 'seçilen dosya');
    });
    pick.appendChild(document.createTextNode('Dosya seç'));
    pick.appendChild(input);
    detay.appendChild(pick);
    panel.appendChild(detay);
    panel.appendChild(out);
    return panel;
  }

  async function initDownload() {
    const root = document.getElementById('main');
    const gameSlug = document.body.dataset.oyun || '';
    const patchFile = document.body.dataset.paket || '';
    const button = document.getElementById('dl-buton');

    if (!/^[a-z0-9][a-z0-9-]{0,59}$/.test(gameSlug) || !patchFile) {
      if (root) showState(root, 'Geçersiz indirme adresi', 'Mağazadan bir oyun seçip indirme sayfasını yeniden aç.');
      return;
    }

    try {
      const data = await getJSON(DATA_URL);
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      const game = games.find(function (item) { return item.slug === gameSlug; });
      const patch = game && (game.yamalar || []).find(function (item) { return item.dosya === patchFile; });

      if (!game || !patch) {
        showState(root, 'Paket bulunamadı', 'Bu indirme bağlantısı artık geçerli değil. Oyun sayfasından tekrar dene.');
        return;
      }

      document.title = patchAd(game, patch) + ' — ' + game.ad + ' | Yamalık';
      // Statik HTML başlığı ve açıklamayı zaten içeriyor; yalnızca eksikse yeniden yaz.
      const statik = document.body.dataset.statik === '1';
      const titleNode = document.getElementById('dl-baslik');
      if (titleNode && !statik) titleNode.textContent = patchAd(game, patch);
      const alt = document.getElementById('dl-alt');
      if (alt && !statik) alt.textContent = game.ad + (game.surum ? ' • Yama v' + game.surum : '') + (patch.boyut ? ' • ' + patch.boyut : '');
      const crumbGame = document.getElementById('dl-crumb-oyun-ad');
      if (crumbGame) {
        crumbGame.textContent = game.ad;
        crumbGame.href = detailHref(game.slug);
      }
      const crumbPatch = document.getElementById('dl-crumb-paket');
      if (crumbPatch) crumbPatch.textContent = patchAd(game, patch) || 'İndirme';
      const back = document.getElementById('dl-geri');
      if (back) back.href = detailHref(game.slug);

      const note = document.getElementById('dl-not');
      if (note && patch.aciklama) note.textContent = patch.aciklama;

      const facts = document.getElementById('dl-facts');
      if (facts) {
        clear(facts);
        [patch.boyut, patch.dosya, patch.dogrulama === 'ok' ? '✓ Doğrulandı' : '']
          .filter(Boolean)
          .forEach(function (text) { facts.appendChild(el('span', 'dl-chip', text)); });
        const hero = facts.parentNode;
        if (hero && !hero.querySelector('.download-count')) {
          const count = el('p', 'dl-count download-count');
          hero.appendChild(count);
          fillCounts(patch, [count]);
        }
      }

      const fileList = document.getElementById('dl-dosya');
      if (fileList) {
        const sha = String(patch.sha256 || '');
        factList(fileList, [
          ['Dosya', patch.dosya],
          ['Boyut', patch.boyut],
          ['Tür', (patch.uzanti || '').toUpperCase()],
          ['Kaynak', patch.harici ? 'GitHub Releases' : 'Yerel sunucu'],
          ['Sürüm', game.surum ? 'v' + game.surum : ''],
          ['Platform', game.etiket],
          ['Güncelleme', patch.tarih || game.guncelleme],
          ['Doğrulama', patch.dogrulama === 'ok' ? (patch.dogrulamaT || 'SHA-256 doğrulandı') : ''],
          ['SHA-256', sha ? sha.slice(0, 16).toUpperCase() + '…' : '']
        ]);
      }

      // Sağ sütundaki ikinci indirme düğmesi (sayfa boyunca erişilebilir).
      const asideButton = document.getElementById('dl-buton-2');
      if (asideButton) {
        asideButton.disabled = false;
        asideButton.addEventListener('click', function () {
          const status2 = document.getElementById('dl-durum-2');
          if (status2) status2.textContent = 'İndirme başlatılıyor…';
          startDownload(game, patch);
        });
      }

      // Mobilde ekranın altında duran indirme çubuğu.
      const mobilBar = document.getElementById('dl-mobil-bar');
      const mobilButton = document.getElementById('dl-mobil-buton');
      const mobilAd = document.getElementById('dl-mobil-ad');
      if (mobilBar && mobilButton) {
        if (mobilAd) mobilAd.textContent = game.ad + ' — ' + patchAd(game, patch);
        mobilButton.disabled = false;
        mobilButton.addEventListener('click', function () { startDownload(game, patch); });
        mobilBar.hidden = false;
        document.body.classList.add('dl-mobil-acik');
      }

      // Tek indirme akışı: ana ve yandaki düğme aynı durumu paylaşsın.
      const durum2 = document.getElementById('dl-durum-2');
      const durum1 = document.getElementById('dl-durum');
      if (durum1 && durum2 && 'MutationObserver' in window) {
        new MutationObserver(function () {
          durum2.textContent = durum1.textContent;
        }).observe(durum1, { childList: true, characterData: true, subtree: true });
      }

      // Full SHA-256 + in-browser verification tool.
      const hashPanelNode = hashPanel(patch);
      const col = document.querySelector('.dl-col');
      if (col) {
        const stepPanel = document.getElementById('dl-adimlar');
        const anchor = stepPanel && stepPanel.closest('.panel');
        if (anchor && anchor.parentNode === col) col.insertBefore(hashPanelNode, anchor.nextSibling);
        else col.appendChild(hashPanelNode);
      }

      const compat = compatibilityPanel(game);
      if (compat && col && !document.querySelector('.compat-panel')) {
        const stepPanel = document.getElementById('dl-adimlar');
        const anchor = stepPanel && stepPanel.closest('.panel');
        if (anchor && anchor.parentNode === col) col.insertBefore(compat, anchor);
        else col.insertBefore(compat, col.firstChild);
      }

      const steps = document.getElementById('dl-adimlar');
      if (steps) {
        clear(steps);
        (game.kurulum || []).forEach(function (step) { steps.appendChild(richText(step, 'li')); });
      }

      const notesPanel = document.getElementById('dl-notlar-panel');
      const notesList = document.getElementById('dl-notlar');
      if (notesPanel && notesList && Array.isArray(game.notlar) && game.notlar.length) {
        clear(notesList);
        game.notlar.forEach(function (item) { notesList.appendChild(richText(item, 'li')); });
        notesPanel.hidden = false;
      }

      if (button) {
        button.disabled = false;
        button.addEventListener('click', function () { startDownload(game, patch); });
      }
    } catch (error) {
      showState(root, 'Veri yüklenemedi', 'veriler/oyunlar.json okunamadı. Dizin betiğini yeniden çalıştır.');
      console.error(error);
    }
  }

  function startDownload(game, patch) {
    const url = safeUrl(patch.yol);
    const status = document.getElementById('dl-durum');
    const ad = document.getElementById('reklam-alani');
    const tokenNode = document.getElementById('dl-token');
    const button = document.getElementById('dl-buton');

    // Reklam alanı yalnızca indirme başladıktan sonra görünür.
    if (ad) ad.hidden = false;

    if (!url) {
      if (status) status.textContent = 'İndirme bağlantısı bulunamadı.';
      return;
    }

    const token = makeToken();
    const stamp = stampName(patch.dosya || 'yama', token);
    logDownload({
      kimlik: token,
      tarih: new Date().toISOString(),
      oyun: game.slug,
      paket: patch.dosya,
      surum: game.surum || ''
    });

    if (tokenNode) {
      tokenNode.hidden = false;
      tokenNode.textContent = 'İndirme kimliği: ' + token;
    }
    if (status) status.textContent = 'İndirme başladı…';
    if (button) button.textContent = 'İndirme başladı ✓';
    const mobilButton = document.getElementById('dl-mobil-buton');
    if (mobilButton) mobilButton.textContent = 'İndirme başladı ✓';

    function tetikle(kaynak, temizle) {
      const link = document.createElement('a');
      link.href = kaynak;
      link.rel = 'noopener';
      link.setAttribute('download', stamp);
      document.body.appendChild(link);
      link.click();
      link.remove();
      if (temizle) setTimeout(function () { URL.revokeObjectURL(kaynak); }, 60000);
    }

    // Yama paketlerini bir kez indirip bellekte tut: böylece
    // "Son indirilen dosyayı doğrula" ek istek ve dosya seçimi yapmadan çalışır.
    if (!/^https?:\/\//i.test(url)) {
      const yerel = kok() + url;
      fetch(yerel, { cache: 'force-cache' })
        .then(function (resp) { return resp.ok ? resp.blob() : null; })
        .then(function (blob) {
          if (blob) {
            sonIndirme = { dosya: patch.dosya || '', blob: blob };
            tetikle(URL.createObjectURL(blob), true);
          } else {
            tetikle(yerel, false);
          }
        })
        .catch(function () { tetikle(yerel, false); });
    } else {
      fetch(url, { cache: 'force-cache' })
        .then(function (resp) { return resp.ok ? resp.blob() : null; })
        .then(function (blob) {
          if (blob) { sonIndirme = { dosya: patch.dosya || '', blob: blob }; }
          tetikle(url, false);
        })
        .catch(function () { tetikle(url, false); });
    }

    setTimeout(function () {
      if (status) status.textContent = 'İndirme tarayıcıya aktarıldı. Sorun olursa butona tekrar bas.';
      if (button) button.textContent = 'Yeniden indir';
    }, 4000);
  }

  function blogCard(post) {
    const card = el('article', 'blog-card');
    const link = el('a', 'blog-card-link');
    link.href = KOK + 'blog/' + encodeURIComponent(post.slug) + '/';

    if (post.kapak) {
      link.appendChild(picture(assetPath(post.kapak), ''));
    }

    const body = el('div', 'blog-card-body');
    if (post.tarih) body.appendChild(el('time', 'blog-date', post.tarih));
    body.appendChild(el('h2', null, post.baslik));
    if (post.ozet) body.appendChild(el('p', null, post.ozet));
    const tags = el('div', 'blog-tags');
    addTags(tags, post.etiketler, 3);
    body.appendChild(tags);
    link.appendChild(body);
    card.appendChild(link);
    return card;
  }

  async function initBlogList() {
    const list = document.getElementById('blog-list');
    try {
      const data = await getJSON(BLOG_URL);
      const posts = Array.isArray(data.yazilar) ? data.yazilar : [];
      // Liste statik üretildiyse gereksiz yeniden çizim yapma.
      if (list && list.querySelector('.blog-card')) return;
      clear(list);
      if (!posts.length) {
        showState(list, 'Henüz yazı yok', 'blogu klasörüne bir yazı ekleyip dizin betiğini çalıştır.');
        return;
      }
      posts.forEach(function (post) { list.appendChild(blogCard(post)); });
    } catch (error) {
      showState(list, 'Blog yüklenemedi', 'veriler/blog.json okunamadı.');
      console.error(error);
    }
  }

  async function initBlogPost() {
    const root = document.getElementById('blog-root');
    // Dizin betiği yazıyı statik HTML olarak üretir; arama motorları
    // JavaScript çalıştırmadan da tam metni görsün diye yeniden çizmiyoruz.
    if (root && root.getAttribute('data-statik') === '1') return;
    const slug = document.body.dataset.yazi || '';
    try {
      const data = await getJSON(BLOG_URL);
      const posts = Array.isArray(data.yazilar) ? data.yazilar : [];
      const post = posts.find(function (item) { return item.slug === slug; });
      if (!post) {
        showState(root, 'Yazı bulunamadı', 'Blog listesinden başka bir yazı seç.');
        return;
      }

      document.title = post.baslik + ' — Yamalık Blog';
      const meta = document.querySelector('meta[name="description"]');
      if (meta && post.ozet) meta.setAttribute('content', post.ozet);

      const crumb = document.getElementById('yazi-crumb');
      if (crumb) crumb.textContent = post.baslik;
      const crumbBlog = document.getElementById('yazi-crumb-blog');
      if (crumbBlog) crumbBlog.href = KOK + 'blog/';

      clear(root);
      const head = el('header', 'blog-head');
      if (post.tarih) head.appendChild(el('time', 'blog-date', post.tarih));
      head.appendChild(el('h1', null, post.baslik));
      const tags = el('div', 'blog-tags');
      addTags(tags, post.etiketler, 6);
      head.appendChild(tags);
      root.appendChild(head);

      if (post.kapak) {
        root.appendChild(picture(assetPath(post.kapak), post.baslik, 'blog-cover'));
      }

      const body = el('div', 'blog-content');
      const blocks = richBlocks(post.icerik || []);
      body.appendChild(blocks);
      root.appendChild(body);

      const back = el('p', 'blog-back');
      const a = el('a', null, '← Tüm yazılar');
      a.href = KOK + 'blog/';
      back.appendChild(a);
      root.appendChild(back);
    } catch (error) {
      showState(root, 'Yazı yüklenemedi', 'veriler/blog.json okunamadı.');
      console.error(error);
    }
  }

  async function init404() {
    const list = document.getElementById('nf-list');
    if (!list) return;
    let data = null;
    try {
      data = await getJSON(DATA_URL);
    } catch (error) {
      // Fallback for local previews where the site does not live under /yamalik/.
      try {
        KOK_OVERRIDE = '';
        data = await getJSON('veriler/oyunlar.json');
      } catch (retryError) {
        data = null;
      }
    }
    try {
      if (!data) throw new Error('no data');
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      clear(list);
      if (!games.length) {
        const head = list.closest('main').querySelector('.section-head');
        if (head) head.hidden = true;
        return;
      }
      sortGames(games, 'yeni').slice(0, 3).forEach(function (game) {
        list.appendChild(gameCard(game));
      });
    } catch (error) {
      const head = list.closest('main') ? list.closest('main').querySelector('.section-head') : null;
      if (head) head.hidden = true;
      clear(list);
    }
  }

  function initCardRail() {
    const list = document.getElementById('cardlist');
    if (!list) return;
    const shell = list.closest('.rail-shell') || list.parentElement;
    const prev = shell.querySelector('[data-rail="prev"]');
    const next = shell.querySelector('[data-rail="next"]');
    if (!prev || !next) return;

    function maxScroll() { return list.scrollWidth - list.clientWidth; }

    function step() {
      const card = list.firstElementChild;
      if (!card) return list.clientWidth;
      const gap = parseFloat(getComputedStyle(list).columnGap) || 0;
      return card.getBoundingClientRect().width + gap;
    }

    function update() {
      const max = maxScroll();
      shell.classList.toggle('no-overflow', max <= 2);
      prev.disabled = list.scrollLeft <= 2;
      next.disabled = list.scrollLeft >= max - 2;
    }

    function kaydir(yon) {
      list.scrollBy({ left: yon * step(), behavior: kaydirmaDavranisi() });
    }

    prev.addEventListener('click', function () { kaydir(-1); });
    next.addEventListener('click', function () { kaydir(1); });
    list.addEventListener('scroll', update, { passive: true });
    list.addEventListener('keydown', function (event) {
      if (event.key === 'ArrowRight') { event.preventDefault(); kaydir(1); }
      else if (event.key === 'ArrowLeft') { event.preventDefault(); kaydir(-1); }
      else if (event.key === 'Home') { event.preventDefault(); list.scrollTo({ left: 0, behavior: kaydirmaDavranisi() }); }
      else if (event.key === 'End') { event.preventDefault(); list.scrollTo({ left: maxScroll(), behavior: kaydirmaDavranisi() }); }
    });
    window.addEventListener('resize', update);
    if ('MutationObserver' in window) {
      new MutationObserver(update).observe(list, { childList: true });
    }
    update();

    // Fare ile tutup çekme: yalnızca mouse için; dokunmatikte yerel kaydırma
    // çalışmaya devam eder.
    list.querySelectorAll('img').forEach(function (img) {
      img.draggable = false;
    });
    // Bağlantı ve görsellerin tarayıcı sürüklemesini kapat; aksi halde
    // tutup çekme yerine yerel bağlantı sürüklemesi başlıyor.
    list.addEventListener('dragstart', function (event) { event.preventDefault(); });

    const ESIK = 5;
    let cekme = null;

    function engelleTik(event) {
      event.preventDefault();
      event.stopPropagation();
    }

    function birak() {
      if (!cekme) return;
      window.removeEventListener('pointermove', hareket);
      window.removeEventListener('pointerup', birak);
      window.removeEventListener('pointercancel', birak);
      const surukledi = cekme.surukledi;
      cekme = null;
      list.classList.remove('is-dragging');
      if (surukledi) {
        // Sürükleme bittiğinde kartın bağlantısı açılmasın.
        list.addEventListener('click', engelleTik, { capture: true, once: true });
        setTimeout(function () { list.removeEventListener('click', engelleTik, true); }, 60);
      }
    }

    function hareket(event) {
      if (!cekme) return;
      const dx = event.clientX - cekme.x;
      if (!cekme.surukledi && Math.abs(dx) <= ESIK) return;
      if (!cekme.surukledi) {
        cekme.surukledi = true;
        list.classList.add('is-dragging');
      }
      event.preventDefault();
      list.scrollLeft = cekme.kaydirma - dx;
    }

    list.addEventListener('pointerdown', function (event) {
      if (event.pointerType !== 'mouse' || event.button !== 0) return;
      cekme = { x: event.clientX, kaydirma: list.scrollLeft, surukledi: false };
      window.addEventListener('pointermove', hareket);
      window.addEventListener('pointerup', birak);
      window.addEventListener('pointercancel', birak);
    });
  }

  function initHeaderSearch() {
    const forms = document.querySelectorAll('.searchbox');
    let records = null;
    let loading = false;

    async function loadRecords() {
      if (records) return records;
      if (!loading) {
        loading = true;
        try {
          const data = await getJSON(INDEX_URL);
          records = Array.isArray(data.kayitlar) ? data.kayitlar : [];
        } catch (error) {
          records = [];
        }
        loading = false;
      }
      return records;
    }

    forms.forEach(function (form) {
      const input = form.querySelector('input[type="search"]');
      const button = form.querySelector('button');
      if (!input || !button) return;

      const suggest = el('div', 'search-suggest');
      suggest.setAttribute('aria-label', 'Arama önerileri');
      form.appendChild(suggest);
      input.setAttribute('aria-autocomplete', 'list');
      input.setAttribute('autocomplete', 'off');
      let aktif = -1;
      let sonKapatma = 0;

      function oneriler() {
        return Array.prototype.filter.call(
          suggest.querySelectorAll('a[href]'),
          function (a) { return a.tabIndex !== -1; }
        );
      }

      function oneriOdakla(index) {
        const links = oneriler();
        if (!links.length) return;
        aktif = (index + links.length) % links.length;
        links[aktif].focus();
      }

      function hideSuggest() {
        clear(suggest);
        suggest.classList.remove('visible');
      }

      function close() {
        hideSuggest();
        sonKapatma = Date.now();
        form.classList.remove('open');
        button.setAttribute('aria-expanded', 'false');
        button.setAttribute('aria-label', 'Aramayı aç');
      }

      function open() {
        form.classList.add('open');
        button.setAttribute('aria-expanded', 'true');
        button.setAttribute('aria-label', 'Ara');
        input.focus();
      }

      function renderSuggest(term, matches) {
        clear(suggest);
        if (!matches.length) {
          suggest.appendChild(el('p', 'search-suggest-empty', 'Sonuç bulunamadı.'));
        } else {
          matches.slice(0, 6).forEach(function (record) {
            suggest.appendChild(resultCard(record));
          });
        }
        const action = form.getAttribute('action') || 'ara.html';
        const all = el('a', 'search-suggest-all', 'Tüm sonuçları gör');
        all.href = action + (action.indexOf('?') === -1 ? '?' : '&') + 'q=' + encodeURIComponent(term);
        suggest.appendChild(all);
        suggest.classList.add('visible');
        aktif = -1;
      }

      async function update() {
        const term = input.value.trim();
        if (!term) {
          hideSuggest();
          return;
        }
        const list = await loadRecords();
        if (input.value.trim() !== term) return;
        const matches = list.filter(function (record) {
          return aramaEslesir((record.metin || '') + ' ' + (record.ad || ''), term);
        });
        renderSuggest(term, matches);
      }

      close();

      // Arama yazılırken üst menü kısa süreliğine yana kayar.
      const header = form.closest('.site-header');
      let kaydirmaZamani = 0;

      input.addEventListener('input', function () {
        if (header && !header.classList.contains('arama-kaydir')) {
          header.classList.add('arama-kaydir');
        }
        clearTimeout(kaydirmaZamani);
        kaydirmaZamani = setTimeout(function () {
          if (header) header.classList.remove('arama-kaydir');
        }, 900);
        update();
      });
      input.addEventListener('focus', function () {
        if (Date.now() - sonKapatma < 250) return;
        if (input.value.trim()) update();
      });
      input.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
          close();
          return;
        }
        if (event.key === 'ArrowDown' && suggest.classList.contains('visible')) {
          event.preventDefault();
          oneriOdakla(aktif + 1);
        } else if (event.key === 'ArrowUp' && suggest.classList.contains('visible')) {
          event.preventDefault();
          oneriOdakla(aktif <= 0 ? oneriler().length - 1 : aktif - 1);
        }
      });

      suggest.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') {
          event.preventDefault();
          close();
          input.focus();
        } else if (event.key === 'ArrowDown') {
          event.preventDefault();
          oneriOdakla(aktif + 1);
        } else if (event.key === 'ArrowUp') {
          event.preventDefault();
          oneriOdakla(aktif - 1);
        } else if (event.key === 'Home') {
          event.preventDefault();
          oneriOdakla(0);
        } else if (event.key === 'End') {
          event.preventDefault();
          oneriOdakla(oneriler().length - 1);
        }
      });

      suggest.addEventListener('focusin', function (event) {
        const links = oneriler();
        const index = links.indexOf(event.target);
        if (index !== -1) aktif = index;
      });

      document.addEventListener('click', function (event) {
        if (!form.contains(event.target)) {
          hideSuggest();
        }
      });
    });
  }

  initCardRail();
  initHeaderSearch();
  const page = document.body.dataset.page;
  if (page === 'magaza') initStore();
  else if (page === 'yamalar') initPatches();
  else if (page === 'detay') initDetail();
  else if (page === 'indirme') initDownload();
  else if (page === 'blog') initBlogList();
  else if (page === 'blog-yazi') initBlogPost();
  else if (page === 'ara') initSearch();
  else if (page === 'destek') initDestek();
  else if (page === '404') init404();
})();
