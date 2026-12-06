'use strict';

/*
 * Yamalik site script
 * All content comes from veriler/oyunlar.json and veriler/arama.json.
 * The JSON is treated as data only: nodes are built with textContent,
 * never with innerHTML, and local paths are validated before use.
 */
(function () {
  const KOK = document.body.dataset.kok || '';
  const DATA_URL = KOK + 'veriler/oyunlar.json';
  const INDEX_URL = KOK + 'veriler/arama.json';
  const BLOG_URL = KOK + 'veriler/blog.json';

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined && text !== null) node.textContent = String(text);
    return node;
  }

  function clear(node) {
    while (node && node.firstChild) node.removeChild(node.firstChild);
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
    return KOK + 'oyun/' + encodeURIComponent(slug) + '/';
  }

  function downloadHref(gameSlug, patch) {
    const slug = (patch && patch.slug) || patchSlug(patch && patch.dosya);
    return KOK + 'indir/' + encodeURIComponent(gameSlug) + '/' + encodeURIComponent(slug) + '/';
  }

  function assetPath(value) {
    const path = safePath(value);
    return path ? KOK + path : '';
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

  function richText(value, tag) {
    const node = el(tag || 'p');
    const parts = String(value === undefined || value === null ? '' : value).split('`');
    parts.forEach(function (part, index) {
      if (!part) return;
      if (index % 2 === 1) node.appendChild(el('code', null, part));
      else node.appendChild(document.createTextNode(part));
    });
    return node;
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

  function gameCard(game) {
    const card = el('article', 'game-card');
    const coverLink = el('a', 'card-cover');
    coverLink.href = detailHref(game.slug);

    const cover = coverOf(game);
    if (cover) {
      const img = el('img');
      img.src = cover;
      img.alt = game.ad + ' kapak görseli';
      img.loading = 'lazy';
      coverLink.appendChild(img);
    }
    if (game.etiket) coverLink.appendChild(el('span', 'card-badge', game.etiket));
    card.appendChild(coverLink);

    const body = el('div', 'card-body');
    const title = el('h3', 'card-title');
    const titleLink = el('a', null, game.ad);
    titleLink.href = detailHref(game.slug);
    title.appendChild(titleLink);
    body.appendChild(title);

    const meta = el('div', 'card-meta');
    addTags(meta, game.turler, 3);
    if (game.surum) meta.appendChild(el('span', 'tag', 'v' + game.surum));
    const patchCount = Array.isArray(game.yamalar) ? game.yamalar.length : 0;
    meta.appendChild(el('span', 'tag', patchCount + ' indirme'));
    body.appendChild(meta);

    if (game.kisa) body.appendChild(el('p', 'card-desc', game.kisa));
    addStats(body, game.istatistikler, 2);

    const foot = el('div', 'card-foot');
    const detail = el('a', 'btn btn-ghost btn-sm', 'Detay');
    detail.href = detailHref(game.slug);
    foot.appendChild(detail);

    const patches = Array.isArray(game.yamalar) ? game.yamalar : [];
    if (patches.length) {
      const download = el('a', 'btn btn-primary btn-sm', 'İndir');
      download.href = downloadHref(game.slug, patches[0]);
      download.title = patches[0].ad || 'Yamayı indir';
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

  function renderFeature(games) {
    const feature = document.getElementById('feature');
    if (!feature || !games.length) return;
    const game = games.find(function (item) { return item.slug === 'scp-containment-breach'; }) || games[0];

    const bg = assetPath((Array.isArray(game.galeri) && game.galeri[0]) || '') || coverOf(game);
    if (bg) {
      const img = document.getElementById('feature-img');
      if (img) {
        img.src = bg;
        img.hidden = false;
        img.alt = '';
      }
    }

    const eyebrow = document.getElementById('feature-eyebrow');
    if (eyebrow) eyebrow.textContent = 'Öne çıkan • ' + (game.etiket || 'PC');

    const title = document.getElementById('feature-title');
    if (title) title.textContent = game.ad;

    const desc = document.getElementById('feature-desc');
    if (desc) desc.textContent = game.kisa || '';

    const pills = document.getElementById('feature-pills');
    if (pills) {
      clear(pills);
      addTags(pills, game.turler, 3, 'pill');
      const patches = Array.isArray(game.yamalar) ? game.yamalar : [];
      if (patches.length) pills.appendChild(el('span', 'pill', patches.length + ' indirme paketi'));
      pills.appendChild(el('span', 'pill', 'Ücretsiz'));
    }

    const actions = document.getElementById('feature-actions');
    if (actions) {
      clear(actions);
      const detail = el('a', 'btn btn-ghost', 'Detayı Gör');
      detail.href = detailHref(game.slug);
      actions.appendChild(detail);

      const patches = Array.isArray(game.yamalar) ? game.yamalar : [];
      if (patches.length) {
        const download = el('a', 'btn btn-primary', 'Yamayı İndir');
        download.href = downloadHref(game.slug, patches[0]);
        actions.appendChild(download);
      }
    }
  }

  async function initStore() {
    const list = document.getElementById('cardlist');
    try {
      const data = await getJSON(DATA_URL);
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      if (!games.length) {
        showState(list, 'Henüz oyun eklenmedi', 'oyunlar klasörüne bir oyun klasörü ekleyip dizin-olustur.ps1 betiğini çalıştır.');
        return;
      }
      renderFeature(games);
      clear(list);
      games.forEach(function (game) { list.appendChild(gameCard(game)); });

      const pillGames = document.getElementById('pill-games');
      const pillPatches = document.getElementById('pill-patches');
      const totalPatches = games.reduce(function (sum, game) {
        return sum + (Array.isArray(game.yamalar) ? game.yamalar.length : 0);
      }, 0);
      if (pillGames) pillGames.textContent = games.length + ' oyun';
      if (pillPatches) pillPatches.textContent = totalPatches + ' indirme paketi';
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
    name.appendChild(document.createTextNode(patch.ad || patch.dosya || 'Yama'));
    info.appendChild(name);
    if (patch.dosya) info.appendChild(el('p', 'patch-file', patch.dosya));
    if (patch.aciklama) info.appendChild(el('p', 'patch-desc', patch.aciklama));
    row.appendChild(info);

    const action = el('div', 'patch-action');
    action.appendChild(el('span', 'patch-size', patch.boyut || ''));
    const download = el('a', 'btn btn-primary btn-sm', 'İndir');
    download.href = downloadHref(game.slug, patch);
    download.setAttribute('aria-label', 'İndir: ' + (patch.ad || patch.dosya));
    action.appendChild(download);
    row.appendChild(action);
    return row;
  }

  async function initPatches() {
    const root = document.getElementById('patch-list');
    try {
      const data = await getJSON(DATA_URL);
      const games = Array.isArray(data.oyunlar) ? data.oyunlar : [];
      const withPatches = games.filter(function (game) {
        return Array.isArray(game.yamalar) && game.yamalar.length > 0;
      });
      clear(root);
      if (!withPatches.length) {
        showState(root, 'Yama bulunamadı', 'Oyun klasörlerinin yamalar alt klasörüne dosya ekleyip dizin betiğini çalıştır.');
        return;
      }

      withPatches.forEach(function (game) {
        const group = el('section', 'patch-group');
        const head = el('div', 'patch-group-head');
        const cover = coverOf(game);
        if (cover) {
          const img = el('img');
          img.src = cover;
          img.alt = game.ad + ' kapak görseli';
          img.loading = 'lazy';
          head.appendChild(img);
        }
        const headText = el('div');
        headText.appendChild(el('h2', null, game.ad));
        const count = game.yamalar.length;
        const version = game.surum ? ' • v' + game.surum : '';
        headText.appendChild(el('p', null, count + ' indirme paketi • ' + (game.etiket || 'PC') + version));
        head.appendChild(headText);

        const detail = el('a', 'btn btn-ghost btn-sm to-detail', 'Oyun sayfası');
        detail.href = detailHref(game.slug);
        head.appendChild(detail);
        group.appendChild(head);

        game.yamalar.forEach(function (patch) { group.appendChild(patchRow(game, patch)); });
        root.appendChild(group);
      });

      const total = withPatches.reduce(function (sum, game) { return sum + game.yamalar.length; }, 0);
      const statGames = document.getElementById('stat-games');
      const statPatches = document.getElementById('stat-patches');
      if (statGames) statGames.textContent = withPatches.length;
      if (statPatches) statPatches.textContent = total;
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
    const count = el('span', 'lb-count');
    count.id = 'lb-count';

    box.appendChild(close);
    box.appendChild(prev);
    box.appendChild(img);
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
    const countNode = box.querySelector('#lb-count');
    let index = 0;
    let lastFocus = null;

    function show(i) {
      index = (i + images.length) % images.length;
      imgNode.src = images[index];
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
      const img = el('img');
      img.src = src;
      img.alt = '';
      img.loading = 'lazy';
      button.appendChild(img);
      button.addEventListener('click', function () { open(i, button); });
      gallery.appendChild(button);
    });
  }

  function buildDetail(game) {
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
    if (cover) {
      const bg = el('img', 'detail-bg');
      bg.src = cover;
      bg.alt = '';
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
      const downloads = el('div');
      patches.forEach(function (patch) {
        const card = el('div', 'download-card');
        card.appendChild(el('h3', null, patch.ad || patch.dosya || 'Yama'));
        const metaText = [patch.dosya, patch.boyut].filter(Boolean).join(' • ');
        card.appendChild(el('p', 'meta', metaText));
        if (patch.aciklama) card.appendChild(el('p', null, patch.aciklama));
        const download = el('a', 'btn btn-primary', 'İndir');
        download.href = downloadHref(game.slug, patch);
        download.title = patch.ad || patch.dosya || 'Yamayı indir';
        card.appendChild(download);
        downloads.appendChild(card);
      });
      downloads.style.display = 'flex';
      downloads.style.flexDirection = 'column';
      downloads.style.gap = '16px';
      aside.appendChild(downloads);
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
      buildDetail(game);
    } catch (error) {
      showState(root, 'Veri yüklenemedi', 'veriler/oyunlar.json okunamadı. Dizin betiğini yeniden çalıştır.');
      console.error(error);
    }
  }

  function resultCard(record) {
    const card = el('article', 'game-card result-card');
    const coverLink = el('a', 'card-cover');
    coverLink.href = detailHref(record.slug);
    const cover = assetPath(record.kapak);
    if (cover) {
      const img = el('img');
      img.src = cover;
      img.alt = record.ad + ' kapak görseli';
      img.loading = 'lazy';
      coverLink.appendChild(img);
    }
    card.appendChild(coverLink);

    const body = el('div', 'card-body');
    const title = el('h3', 'card-title');
    const link = el('a', null, record.ad);
    link.href = detailHref(record.slug);
    title.appendChild(link);
    body.appendChild(title);
    if (record.kisa) body.appendChild(el('p', 'card-desc', record.kisa));

    const foot = el('div', 'card-foot');
    const detail = el('a', 'btn btn-ghost btn-sm', 'Detay');
    detail.href = detailHref(record.slug);
    foot.appendChild(detail);
    body.appendChild(foot);
    card.appendChild(body);
    return card;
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

    function run(updateUrl) {
      const term = trLower(input.value.trim());
      const matches = records.filter(function (record) {
        if (!term) return true;
        return trLower(record.metin).includes(term) || trLower(record.ad).includes(term);
      });

      clear(list);
      matches.forEach(function (record) { list.appendChild(resultCard(record)); });

      if (meta) {
        if (!records.length) meta.textContent = 'Arama dizininde kayıt yok.';
        else if (!term) meta.textContent = matches.length + ' oyun listeleniyor. Aramak için yazmaya başla.';
        else meta.textContent = matches.length + ' sonuç: “' + input.value.trim() + '”';
      }

      if (!matches.length) {
        showState(list, 'Sonuç bulunamadı', 'Farklı bir oyun adı, tür veya yama adı dene.');
      }

      if (updateUrl) {
        const url = new URL(window.location.href);
        if (input.value.trim()) url.searchParams.set('q', input.value.trim());
        else url.searchParams.delete('q');
        window.history.replaceState(null, '', url);
      }
    }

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

      document.title = (patch.ad || patch.dosya) + ' — ' + game.ad + ' | Yamalık';
      const titleNode = document.getElementById('dl-baslik');
      if (titleNode) titleNode.textContent = patch.ad || patch.dosya;
      const alt = document.getElementById('dl-alt');
      if (alt) alt.textContent = game.ad + (game.surum ? ' • Yama v' + game.surum : '') + (patch.boyut ? ' • ' + patch.boyut : '');

      const crumbGame = document.getElementById('dl-crumb-oyun');
      if (crumbGame) {
        crumbGame.textContent = game.ad;
        crumbGame.href = detailHref(game.slug);
      }
      const crumbPatch = document.getElementById('dl-crumb-paket');
      if (crumbPatch) crumbPatch.textContent = patch.ad || 'İndirme';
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
      }

      const fileList = document.getElementById('dl-dosya');
      if (fileList) {
        factList(fileList, [
          ['Dosya', patch.dosya],
          ['Boyut', patch.boyut],
          ['Sürüm', game.surum ? 'v' + game.surum : ''],
          ['Tür', (patch.uzanti || '').toUpperCase()],
          ['Kaynak', patch.harici ? 'GitHub Releases' : 'Yerel sunucu'],
          ['SHA-256', patch.sha256 ? patch.sha256.slice(0, 16) + '…' : ''],
          ['Doğrulama', patch.dogrulama === 'ok' ? (patch.dogrulamaT || 'ok') : '']
        ]);
      }

      const steps = document.getElementById('dl-adimlar');
      if (steps) {
        clear(steps);
        (game.kurulum || []).forEach(function (step) { steps.appendChild(richText(step, 'li')); });
      }

      const notesPanel = document.getElementById('dl-notlar-panel');
      const notesList = document.getElementById('dl-notlar');
      if (notesPanel && notesList && Array.isArray(game.notlar) && game.notlar.length) {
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

    const link = document.createElement('a');
    link.href = url;
    link.rel = 'noopener';
    link.setAttribute('download', stamp);
    document.body.appendChild(link);
    link.click();
    link.remove();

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
      const img = el('img');
      img.src = assetPath(post.kapak);
      img.alt = '';
      img.loading = 'lazy';
      link.appendChild(img);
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
        const img = el('img', 'blog-cover');
        img.src = assetPath(post.kapak);
        img.alt = post.baslik;
        root.appendChild(img);
      }

      const body = el('div', 'blog-content');
      (post.icerik || []).forEach(function (paragraph) { body.appendChild(richText(paragraph)); });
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

  const page = document.body.dataset.page;
  if (page === 'magaza') initStore();
  else if (page === 'yamalar') initPatches();
  else if (page === 'detay') initDetail();
  else if (page === 'indirme') initDownload();
  else if (page === 'blog') initBlogList();
  else if (page === 'blog-yazi') initBlogPost();
  else if (page === 'ara') initSearch();
})();
