/* SLopti - промо-сайт: появление блоков при скролле и интерактивный мокап интерфейса.
   Чистый Vanilla JS, без библиотек. */
(() => {
    'use strict';

    const $ = (sel, root = document) => root.querySelector(sel);
    const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

    function escapeHtml(s) {
        return String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    function fmt(n) {
        return Math.ceil(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
    }

    function fallbackCopy(text) {
        const ta = document.createElement('textarea');
        ta.value = text;
        ta.setAttribute('readonly', '');
        ta.style.position = 'fixed';
        ta.style.top = '-1000px';
        ta.style.opacity = '0';
        document.body.appendChild(ta);
        ta.select();
        try { document.execCommand('copy'); } catch (e) { /* игнорируем */ }
        document.body.removeChild(ta);
    }

    function copyText(text) {
        if (navigator.clipboard && navigator.clipboard.writeText) {
            return navigator.clipboard.writeText(text).catch(() => fallbackCopy(text));
        }
        fallbackCopy(text);
        return Promise.resolve();
    }

    /* ============================================================
       Появление блоков при скролле
       ============================================================ */
    const revealEls = $$('.reveal');
    if ('IntersectionObserver' in window) {
        const io = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('is-visible');
                    io.unobserve(entry.target);
                }
            });
        }, { threshold: 0.1, rootMargin: '0px 0px -36px 0px' });
        revealEls.forEach((el) => io.observe(el));
    } else {
        revealEls.forEach((el) => el.classList.add('is-visible'));
    }

    /* ============================================================
       Мокап: общие элементы
       ============================================================ */
    const mockup = document.getElementById('mockup');
    if (!mockup) return;

    const mkContent = document.getElementById('mkContent');
    const mkStatus = document.getElementById('mkStatus');
    const mkNav = document.getElementById('mkNav');
    const mkThemeSelect = document.getElementById('mkThemeSelect');
    const mkAccentHex = document.getElementById('mkAccentHex');
    const mkAccentName = document.getElementById('mkAccentName');
    const themeChips = $$('.theme-chip');

    const THEMES = {
        ObsidianRust: { name: 'Obsidian Rust', accent: '#D95338' },
        PureOLED: { name: 'Pure OLED', accent: '#F4F4F5' },
        CarbonEmerald: { name: 'Carbon Emerald', accent: '#10B981' },
        MidnightCobalt: { name: 'Midnight Cobalt', accent: '#3B82F6' },
        StealthAmber: { name: 'Stealth Amber', accent: '#F59E0B' },
        MonochromeSlate: { name: 'Monochrome Slate', accent: '#94A3B8' },
        CrimsonTactical: { name: 'Crimson Tactical', accent: '#EF4444' },
        ArcticCyan: { name: 'Arctic Cyan', accent: '#06B6D4' },
        RoyalViolet: { name: 'Royal Violet', accent: '#8B5CF6' },
        SulfurLime: { name: 'Sulfur Lime', accent: '#84CC16' },
        CopperSand: { name: 'Copper Sand', accent: '#EA580C' },
        DeepGraphite: { name: 'Deep Graphite', accent: '#E4E4E7' }
    };

    function setStatus(text) {
        if (mkStatus) mkStatus.textContent = text;
    }

    function setTheme(id) {
        if (!THEMES[id]) return;
        mockup.dataset.theme = id;
        themeChips.forEach((chip) => chip.classList.toggle('is-active', chip.dataset.theme === id));
        if (mkThemeSelect) mkThemeSelect.value = id;
        if (mkAccentHex) mkAccentHex.textContent = THEMES[id].accent;
        if (mkAccentName) mkAccentName.textContent = THEMES[id].name;
        setStatus('Тема оформления: ' + THEMES[id].name);
    }

    themeChips.forEach((chip) => chip.addEventListener('click', () => setTheme(chip.dataset.theme)));
    if (mkThemeSelect) mkThemeSelect.addEventListener('change', () => setTheme(mkThemeSelect.value));

    /* ============================================================
       Данные: коды камер
       ============================================================ */
    const CCTV = [
        ['OILRIG2L1', 'Нижний уровень, секция 1', 'Большая нефтевышка'],
        ['OILRIG2L2', 'Нижний уровень, секция 2', 'Большая нефтевышка'],
        ['OILRIG2L3A', 'Уровень 3, секция A', 'Большая нефтевышка'],
        ['OILRIG2L3B', 'Уровень 3, секция B', 'Большая нефтевышка'],
        ['OILRIG2L4', 'Уровень 4, центральная палуба', 'Большая нефтевышка'],
        ['OILRIG2L5', 'Уровень 5, верхняя палуба', 'Большая нефтевышка'],
        ['OILRIG2L6A', 'Уровень 6, секция A', 'Большая нефтевышка'],
        ['OILRIG2L6B', 'Уровень 6, секция B', 'Большая нефтевышка'],
        ['OILRIG2L6C', 'Уровень 6, секция C', 'Большая нефтевышка'],
        ['OILRIG2L6D', 'Уровень 6, секция D', 'Большая нефтевышка'],
        ['OILRIG2DOCK', 'Док / причал', 'Большая нефтевышка'],
        ['OILRIG2HELI', 'Вертолётная площадка', 'Большая нефтевышка'],
        ['OILRIG2EXHAUST', 'Выхлопная шахта / факел', 'Большая нефтевышка'],
        ['OILRIG1L1', 'Уровень 1, лестница', 'Малая нефтевышка'],
        ['OILRIG1L2', 'Уровень 2, палуба', 'Малая нефтевышка'],
        ['OILRIG1L3', 'Уровень 3, палуба', 'Малая нефтевышка'],
        ['OILRIG1L4', 'Верхний уровень', 'Малая нефтевышка'],
        ['OILRIG1DOCK', 'Док / причал', 'Малая нефтевышка'],
        ['OILRIG1HELI', 'Вертолётная площадка', 'Малая нефтевышка'],
        ['DOME1', 'Купол - внутренняя камера', 'Космодром'],
        ['DOMETOP', 'Купол - верхняя точка', 'Космодром'],
        ['DOMEENTRANCE', 'Купол - вход', 'Космодром'],
        ['COMPOUNDSTREET', 'Компаунд - улица', 'Космодром'],
        ['COMPOUNDMUSIC', 'Компаунд - музыкальная сцена', 'Космодром'],
        ['COMPOUNDCRUDE', 'Компаунд - нефтепереработка', 'Космодром'],
        ['COMPOUNDCHILL', 'Компаунд - chill-зона', 'Космодром'],
        ['AIRFIELDHELIPAD', 'Вертолётная площадка', 'Аэропорт'],
        ['CASINO', 'Казино', 'Город бандитов'],
        ['TOWNWEAPONS', 'Оружейный магазин', 'Город бандитов'],
        ['COMPOUNDSTREET', 'Улица', 'Мирный город'],
        ['COMPOUNDMUSIC', 'Музыкальная сцена', 'Мирный город'],
        ['COMPOUNDCRUDE', 'Нефтепереработка', 'Мирный город'],
        ['COMPOUNDCHILL', 'Chill-зона', 'Мирный город'],
        ['DOME1', 'Внутренняя камера', 'Купол'],
        ['DOMETOP', 'Верхняя точка', 'Купол'],
        ['DOMEENTRANCE', 'Вход', 'Купол'],
        ['FERRYDOCK', 'Док', 'Паромный терминал'],
        ['FERRYPARKING', 'Парковка', 'Паромный терминал'],
        ['FERRYLOT1', 'Стоянка 1', 'Паромный терминал'],
        ['FERRYLOT2', 'Стоянка 2', 'Паромный терминал']
    ];

    const DYNAMIC_TEMPLATES = ['AUXPOWER****', 'BRIG****', 'CANTINA****', 'CAPTAINQUARTER****', 'CLASSIFIED****', 'CREWQUARTERS****',
        'HALLWAY****', 'INFIRMARY****', 'LAB****', 'LOCKERROOM****', 'OPERATIONS****', 'SECURITYHALL****', 'TECHCABINET****',
        'SILOEXIT1****', 'SILOEXIT2****', 'SILOMISSILE****', 'SILOSHIPPING****', 'SILOTOWER****'];

    let cctvQuery = '';

    function cctvFiltered() {
        const q = cctvQuery.trim().toLowerCase();
        if (!q) return CCTV;
        return CCTV.filter(([code, name, loc]) =>
            code.toLowerCase().includes(q) || name.toLowerCase().includes(q) || loc.toLowerCase().includes(q));
    }

    function cctvListHtml() {
        const list = cctvFiltered();
        if (!list.length) return '<div class="mk-empty">Ничего не найдено - измените запрос.</div>';
        const shown = list.slice(0, 14);
        let html = shown.map(([code, name, loc]) =>
            `<div class="mk-list-row"><span class="mk-list-main"><span><b class="mk-mono" style="color:var(--m-accent)">${escapeHtml(code)}</b> - ${escapeHtml(name)}</span>` +
            `<span class="mk-list-loc">${escapeHtml(loc)}</span></span>` +
            `<button type="button" class="mk-copy" data-copy="${escapeHtml(code)}">Копировать</button></div>`).join('');
        if (list.length > shown.length) html += `<div class="mk-empty">… ещё ${list.length - shown.length} кодов - уточните поиск</div>`;
        return html;
    }

    /* ============================================================
       Данные: рейд-калькулятор
       ============================================================ */
    const RAID_TARGETS = ['Стена / фундамент / потолок', 'Обычная дверь', 'Гаражная дверь', 'Двойная дверь',
        'Оконная решётка', 'Шкаф с инструментами (TC)', 'Автотурель', 'Высокая внешняя стена'];
    const RAID_MATS = ['Дерево', 'Камень', 'Металл', 'МВК / Армор'];
    const RAID_HP = [
        [250, 500, 750, 2000],
        [200, 250, 250, 800],
        [750, 1000, 1500, 1500],
        [400, 500, 500, 800],
        [150, 200, 250, 500],
        [250, 250, 250, 500],
        [300, 400, 500, 500],
        [500, 750, 1000, 1500]
    ];
    const EXPLOSIVES = [
        { name: 'C4', dmg: 550, sulfur: 2100, gunpowder: 200, charcoal: 4000, cloth: 5, metal: 200, circuits: 2 },
        { name: 'Ракета', dmg: 275, sulfur: 1400, gunpowder: 140, charcoal: 2800, cloth: 0, metal: 0, circuits: 0 },
        { name: 'Скоростная ракета (HV)', dmg: 337, sulfur: 700, gunpowder: 70, charcoal: 1400, cloth: 0, metal: 0, circuits: 0 },
        { name: 'Сачель', dmg: 50, sulfur: 480, gunpowder: 48, charcoal: 960, cloth: 0, metal: 0, circuits: 0 },
        { name: 'Бобовка', dmg: 22, sulfur: 60, gunpowder: 6, charcoal: 120, cloth: 0, metal: 0, circuits: 0 },
        { name: 'Разрывные 5.56', dmg: 7.5, sulfur: 55, gunpowder: 5, charcoal: 100, cloth: 0, metal: 5, circuits: 0 }
    ];

    const raid = { target: 0, mat: 2, qty: '1', resIdx: 0, items: [{ target: 0, mat: 2, qty: 1 }] };

    function raidTotals() {
        return EXPLOSIVES.map((e) => {
            let count = 0;
            raid.items.forEach((it) => {
                const hp = RAID_HP[it.target][it.mat];
                count += Math.ceil(hp / e.dmg) * it.qty;
            });
            return count;
        });
    }

    /* ============================================================
       Прицел: SVG-превью
       ============================================================ */
    const crossState = { type: 'cross', color: '#FFFFFF' };
    const CROSS_TYPES = [['cross', 'Крест'], ['tcross', 'Т-образный'], ['dot', 'Точка'], ['circle', 'Круг'], ['chevron', 'Шеврон'], ['combo', 'Комбо']];
    const CROSS_COLORS = ['#FFFFFF', '#D95338', '#EF4444', '#22C55E', '#FACC15', '#22D3EE'];

    function crossShapes(type, color) {
        const cx = 150, cy = 98, gap = 9, len = 24, th = 3, out = '#08080A';
        const lines = [];
        const circles = [];
        const addCross = () => {
            lines.push([cx - gap - len, cy, cx - gap, cy], [cx + gap, cy, cx + gap + len, cy], [cx, cy - gap - len, cx, cy - gap], [cx, cy + gap, cx, cy + gap + len]);
        };
        if (type === 'cross') addCross();
        if (type === 'tcross') lines.push([cx - gap - len, cy, cx - gap, cy], [cx + gap, cy, cx + gap + len, cy], [cx, cy + gap, cx, cy + gap + len]);
        if (type === 'circle') circles.push(gap + len);
        if (type === 'combo') { circles.push(gap + len); addCross(); }
        if (type === 'dot') {
            return `<circle cx="${cx}" cy="${cy}" r="5" fill="${out}"/><circle cx="${cx}" cy="${cy}" r="2.6" fill="${color}"/>`;
        }
        const emit = (stroke, width) => {
            let s = '';
            lines.forEach((l) => { s += `<line x1="${l[0]}" y1="${l[1]}" x2="${l[2]}" y2="${l[3]}" stroke="${stroke}" stroke-width="${width}" stroke-linecap="round"/>`; });
            circles.forEach((r) => { s += `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="${stroke}" stroke-width="${width}"/>`; });
            if (type === 'chevron') {
                s += `<polyline points="${cx - 22},${cy + gap - len} ${cx},${cy + gap + 2} ${cx + 22},${cy + gap - len}" fill="none" stroke="${stroke}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round"/>`;
            }
            return s;
        };
        return emit(out, th + 4) + emit(color, th);
    }

    function previewSvg() {
        return `<svg viewBox="0 0 300 196" preserveAspectRatio="xMidYMid slice" role="img" aria-label="Превью прицела на фоне яркого неба">
            <rect width="300" height="196" fill="#86B3D9"/>
            <ellipse cx="56" cy="46" rx="40" ry="13" fill="#D8E8F4"/>
            <ellipse cx="76" cy="42" rx="26" ry="11" fill="#D8E8F4"/>
            <ellipse cx="222" cy="34" rx="46" ry="14" fill="#D8E8F4"/>
            <ellipse cx="240" cy="158" rx="30" ry="9" fill="#D8E8F4"/>
            <rect y="172" width="300" height="24" fill="#6E9CC4"/>
            ${crossShapes(crossState.type, crossState.color)}
        </svg>`;
    }

    /* ============================================================
       Панели вкладок
       ============================================================ */
    function diagRow(kind, label, title, detail) {
        return `<div class="mk-table-row"><span><span class="mk-badge-status mk-st-${kind}">${label}</span></span>` +
            `<span class="mk-row-title">${escapeHtml(title)}</span>` +
            `<span class="mk-row-detail">${detail}</span></div>`;
    }

    function panelDiag() {
        return `
        <div class="mk-h1">Диагностика системы</div>
        <div class="mk-sub">Hardware &amp; Bottleneck Scanner: WMI и реестр Windows, проверка подключения монитора, XMP, SSD/HDD, схемы питания, HAGS и параметров запуска Rust.</div>
        <div class="mk-toolbar">
            <span class="mk-btn">Сканировать заново</span>
            <span class="mk-btn mk-btn-primary">Автоисправить под моё железо</span>
            <span class="mk-mono" style="font-size:11px;color:var(--m-dim)">Обновлено: 12:04:31</span>
        </div>
        <div class="mk-card">
            ${diagRow('ok', 'НОРМА', 'Процессор', 'AMD Ryzen 5 5600 6-Core Processor\n6 физических ядер / 12 логических потоков · макс. 3500 МГц')}
            ${diagRow('warn', 'ВНИМАНИЕ', 'Видеокарта', 'NVIDIA GeForce RTX 3060 (12 ГБ VRAM, дискретная)\nIntel UHD Graphics 730 (встроенная) ← активна\nМонитор подключён к встроенной графике! Подключите кабель к дискретной видеокарте.')}
            ${diagRow('warn', 'ВНИМАНИЕ', 'Оперативная память', '16 ГБ · 2/4 слотов · реальная частота 2133 МГц\n2133 МГц - вероятно, выключен профиль XMP / EXPO в BIOS.')}
            ${diagRow('ok', 'НОРМА', 'Накопители', 'C: - SSD\nD: - SSD\nWindows: SSD · Файл подкачки: SSD · Rust: SSD')}
            ${diagRow('warn', 'ВНИМАНИЕ', 'Схема питания', 'Активна: «Баланс»\nВключите «Максимальную производительность» на вкладке «Система и Сеть».')}
            ${diagRow('warn', 'ВНИМАНИЕ', 'HAGS', 'Выключено - включите на вкладке «Система и Сеть» (требуется перезагрузка).')}
            ${diagRow('warn', 'ВНИМАНИЕ', 'Запуск Rust', 'Найдены проблемы в параметрах запуска: «-force-feature-level-11-0 -gc.buffer 512»\n- устаревший флаг -force-feature-level-*\n- -gc.buffer 512 - не рекомендуется (используйте 1024 / 2048 / 4096)')}
            ${diagRow('ok', 'НОРМА', 'Папка Rust', 'C:\\SteamLibrary\\steamapps\\common\\Rust')}
        </div>
        <div class="mk-card" style="margin-bottom:0;">
            <div class="mk-card-title">Итог</div>
            <div class="mk-row-detail">Проверено пунктов: 8. Норма - 3, внимание - 5, критично - 0. Рекомендуется выполнить «Автоисправить под моё железо».</div>
        </div>`;
    }

    function panelConfig() {
        const tabs = ['Пресеты', 'Потоки и память', 'Графика и LOD', 'Освещение и эффекты', 'Звук, сеть и камера', 'Весь client.cfg'];
        const tabChips = tabs.map((t, i) => `<span class="mk-chip${i === 1 ? ' is-active' : ''}">${t}</span>`).join('');
        const param = (key, title, pct, value, desc) => `
            <div class="mk-param-row">
                <div class="mk-param-head"><span class="mk-mono mk-param-key">${key}</span><span class="mk-param-title">${title}</span></div>
                <div class="mk-slider" style="grid-template-columns:1fr 38px;"><div class="bar"><i style="width:${pct}%"></i><b style="left:${pct}%"></b></div><span class="val">${value}</span></div>
                <div class="mk-param-desc">${desc}</div>
            </div>`;
        return `
        <div class="mk-h1">Конфигуратор Rust</div>
        <div class="mk-sub">50+ параметров client.cfg на подвкладках, 3 пресета и raw-редактор всего файла. У каждого параметра - описание влияния на FPS и картинку.</div>
        <div class="mk-card">
            <div class="mk-kv"><span>Папка Rust</span><span>C:\\SteamLibrary\\steamapps\\common\\Rust</span></div>
            <div class="mk-kv"><span>client.cfg</span><span>найден · резервная копия перед каждой записью</span></div>
        </div>
        <div class="mk-chips" style="margin-bottom:10px;">${tabChips}</div>
        <div class="mk-card">
            <div class="mk-card-title">Потоки и память · 8 параметров</div>
            ${param('gc.buffer', 'Буфер сборщика мусора', 50, '2048', 'Больший буфер реже запускает сборку мусора - меньше микрофризов. 1024 для 8 ГБ ОЗУ, 2048 для 16 ГБ, 4096 для 32 ГБ.')}
            ${param('graphics.fov', 'Угол обзора (FOV)', 100, '90', '90 - максимальный обзор для PvP. Меньше 90 - картинка крупнее, но периферия хуже видна.')}
            ${param('graphics.vm_fov_scale', 'Масштаб рук и оружия', 35, '0.6', 'Меньше 1 - оружие компактнее и не закрывает пол-экрана. 0.5-0.7 - популярный PvP-вариант.')}
            ${param('client.headlerp', 'Возврат головы после Alt-осмотра', 25, '3', 'Чем меньше значение, тем быстрее камера возвращается за спину. 2-4 - для PvP.')}
        </div>
        <div class="mk-grid-3">
            <div class="mk-preset">
                <h4>Слабый CPU / Средний GPU <span class="mk-badge">Баланс</span></h4>
                <pre class="mk-code">graphics.quality "2"
gc.buffer "2048"
graphics.shadowdistance "50"
water.quality "0"
tree.quality "25"
mesh.quality "100"</pre>
                <span class="mk-btn mk-btn-primary">Применить</span>
            </div>
            <div class="mk-preset">
                <h4>Максимальный FPS <span class="mk-badge">PvP</span></h4>
                <pre class="mk-code">graphics.quality "0"
gc.buffer "2048"
graphics.shadowdistance "0"
water.quality "0"
tree.quality "0"
effects.maxgibs "0"</pre>
                <span class="mk-btn mk-btn-primary">Применить</span>
            </div>
            <div class="mk-preset">
                <h4>Чистая картинка <span class="mk-badge">Без фризов</span></h4>
                <pre class="mk-code">graphics.quality "2"
gc.buffer "2048"
graphics.shadowdistance "150"
water.quality "1"
tree.quality "100"
mesh.quality "100"</pre>
                <span class="mk-btn mk-btn-primary">Применить</span>
            </div>
        </div>
        <div class="mk-card" style="margin-top:12px;margin-bottom:0;">
            <div class="mk-card-title">Весь client.cfg - raw-редактор</div>
            <div class="mk-sub" style="margin-bottom:6px;">Поиск по ключу и редактирование любого значения прямо в окне. Остальные строки файла не изменяются.</div>
            <div class="mk-list">
                <div class="mk-list-row"><span class="mk-mono">graphics.quality</span><span class="mk-mono" style="color:var(--m-accent)">2</span></div>
                <div class="mk-list-row"><span class="mk-mono">graphics.vm_fov_scale</span><span class="mk-mono" style="color:var(--m-accent)">0.6</span></div>
                <div class="mk-list-row"><span class="mk-mono">player.recoilcomp</span><span class="mk-mono" style="color:var(--m-accent)">True</span></div>
            </div>
        </div>`;
    }

    function panelBinds() {
        const rows = [
            ['Комбат-зум (FOV 90 -> 70)', 'mouse4 / mouse5', 'graphics.fov 70 · graphics.fov 90', true],
            ['Приближение и отдаление рук', 'f6 / f7', 'graphics.vm_fov_scale 0.5 · 1', true],
            ['Автобег + автоспринт', '=', '+forward;+sprint', true],
            ['Автоатака и автофарм', 'f4', 'attack;duck', true],
            ['Умный автохил (слот 4)', 'f3', 'slot4;+attack', true],
            ['Супер-прыжок / подсадка', 'v', '+jump;+duck', true],
            ['Быстрый лут (Hover Loot)', 'h', '+hoverloot', true],
            ['Мгновенный суицид', 'end', 'kill', false]
        ].map(([title, key, cmd, on]) => `
            <div class="mk-bind-row">
                <span class="mk-toggle${on ? '' : ' off'}"></span>
                <span class="mk-bind-title">${title}</span>
                <span class="mk-bind-key mk-mono">${key}</span>
                <span class="mk-bind-cmd mk-mono">${cmd}</span>
            </div>`).join('');

        return `
        <div class="mk-h1">PvP-бинды и фишки (keys.cfg)</div>
        <div class="mk-sub">Клик по полю клавиши - и нажимаете нужную кнопку на клавиатуре или мыши. Старые бинды игрока на другие клавиши сохраняются, перед записью создаётся бэкап.</div>
        <div class="mk-toolbar">
            <span class="mk-btn mk-btn-primary">Записать выбранные бинды в keys.cfg</span>
            <span class="mk-btn">Перечитать keys.cfg</span>
            <span class="mk-btn">Откатить keys.cfg</span>
        </div>
        <div class="mk-card">
            ${rows}
        </div>
        <div class="mk-card" style="margin-bottom:0;">
            <div class="mk-card-title">Свой бинд</div>
            <div class="mk-toolbar" style="margin-bottom:6px;">
                <span class="mk-chip">f8</span>
                <input class="mk-input" style="flex:1;min-width:160px;" value="slot6;+use" readonly aria-label="Команда своего бинда">
                <span class="mk-btn mk-btn-primary">Добавить</span>
            </div>
            <div class="mk-note">Свои бинды сохраняются между запусками и записываются вместе с остальными. Макросы отдачи и автоматизация стрельбы не используются - только штатные консольные команды Rust.</div>
        </div>`;
    }

    function panelTweaks() {
        const row = (riskClass, riskText, title, what, attention, applied) => `
            <div class="mk-card" style="margin-bottom:10px;">
                <div class="mk-tweak-head"><span class="mk-row-title">${title}</span><span class="mk-badge-status ${riskClass}">${riskText}</span></div>
                <div class="mk-row-detail">${what}</div>
                <div class="mk-row-detail" style="opacity:.78">${attention}</div>
                <div class="mk-tweak-foot"><span class="mk-badge-status ${applied ? 'mk-st-ok' : 'mk-st-info'}">${applied ? 'ПРИМЕНЕНО' : 'НЕ ПРИМЕНЕНО'}</span><span class="mk-btn ${applied ? '' : 'mk-btn-primary'}">Применить</span></div>
            </div>`;

        return `
        <div class="mk-h1">Система и Сеть</div>
        <div class="mk-sub">34 твика с уровнями риска: Безопасно, Умеренно, Опасно. У каждого - что делает и какой побочный эффект. Перед опасным твиком появляется окно подтверждения и создаётся .reg-бэкап.</div>
        <div class="mk-chips" style="margin-bottom:8px;">
            <span class="mk-chip is-active">Все (34)</span>
            <span class="mk-chip">Только безопасные (15)</span>
            <span class="mk-chip">Умеренные (17)</span>
            <span class="mk-chip">Опасные (2)</span>
        </div>
        <div class="mk-toolbar">
            <span class="mk-btn mk-btn-primary">Применить только безопасные твики (Рекомендуется)</span>
        </div>
        <div class="mk-card">
            <div class="mk-card-title">Очиститель кэша ОЗУ (Standby List) <span class="mk-badge-status mk-st-ok">БЕЗОПАСНО</span></div>
            <div class="mk-mono" style="font-size:22px;font-weight:600;color:var(--m-accent)">76%</div>
            <div class="mk-sub" style="margin:2px 0 8px;">Занято 12,2 ГБ из 16,0 ГБ · свободно 3,8 ГБ</div>
            <div class="mk-opt-row"><span class="mk-opt"><span class="mk-toggle"></span>Автоочистка при занятой ОЗУ более 80%</span></div>
            <div class="mk-note">Очистка Standby List убирает из памяти кэш файлов, который Windows держит «на всякий случай». Освобождает ОЗУ без перезагрузки и убирает фризы на 16 ГБ памяти.</div>
        </div>
        ${row('mk-st-ok', 'БЕЗОПАСНО', 'Схема питания «Максимальная производительность»', 'Что делает: процессор не сбрасывает частоту в играх и фоновых задачах, FPS ровнее.', 'Побочный эффект: чуть выше энергопотребление и нагрев в простое.', true)}
        ${row('mk-st-warn', 'УМЕРЕННО', 'Отключение парковки ядер CPU (Core Parking = 100%)', 'Что делает: запрещает Windows усыплять часть ядер в простое, FPS стабильнее в динамичных сценах.', 'Внимание: выше нагрев и энергопотребление в простое, ноутбуки быстрее разряжаются.', false)}
        ${row('mk-st-warn', 'УМЕРЕННО', 'Отключение сжатия памяти (Disable-MMAgent -mc)', 'Что делает: меньше нагрузки на CPU во время игры, меньше микрофризов.', 'Внимание: при 16 ГБ ОЗУ и меньше система раньше начнёт использовать файл подкачки на SSD.', false)}
        ${row('mk-st-crit', 'ОПАСНО / ДЛЯ ПРОДВИНУТЫХ', 'Отключение митигаций Spectre / Meltdown', 'Что делает: даёт заметный прирост FPS на старых Intel (например, i3-10100F).', 'Внимание: снижает защиту системы от уязвимостей CPU. Перед применением - окно подтверждения и .reg-бэкап.', false)}
        <div class="mk-note">Показаны 4 из 34 твиков. Полный список в приложении: Процессор и питание, Видеокарта и инпут-лаг, Оперативная память, Службы и телеметрия, Сеть, Интерфейс Windows.</div>`;
    }

    function panelStretch() {
        return `
        <div class="mk-h1">Растяг экрана (Stretched Res)</div>
        <div class="mk-sub">Смена разрешения Windows через EnumDisplaySettings / ChangeDisplaySettingsEx. Файлы Rust не изменяются.</div>
        <div class="mk-card">
            <div class="mk-card-title" style="font-size:10.5px;letter-spacing:.04em;color:var(--m-dim)">ТЕКУЩЕЕ РАЗРЕШЕНИЕ</div>
            <div class="mk-mono" style="font-size:22px;font-weight:600;color:var(--m-accent)">1920×1080 @ 144 Гц</div>
            <div class="mk-mono" style="font-size:12px;color:var(--m-muted);margin-top:4px;">Нативное разрешение: 1920×1080 @ 144 Гц</div>
            <div class="mk-note">Чтобы картинка растянулась на весь экран, в панели NVIDIA / AMD выберите масштабирование «Полноэкранный режим», а в Rust - «Полный экран» или «Оконный без рамки».</div>
        </div>
        <div class="mk-card">
            <div class="mk-card-title">Пресеты популярных PvP-разрешений (мониторы 16:9)</div>
            <div class="mk-res-presets">
                <div class="mk-res-btn"><strong>1440×1080</strong><span>4:3 FHD</span></div>
                <div class="mk-res-btn"><strong>1280×1024</strong><span>5:4</span></div>
                <div class="mk-res-btn"><strong>1280×960</strong><span>4:3</span></div>
                <div class="mk-res-btn"><strong>1680×1050</strong><span>16:10</span></div>
                <div class="mk-res-btn"><strong>1080×1080</strong><span>1:1</span></div>
            </div>
        </div>
        <div class="mk-grid-3">
            <div class="mk-card" style="margin-bottom:0;">
                <div class="mk-card-title">Своё разрешение</div>
                <div class="mk-toolbar" style="margin-bottom:8px;">
                    <input class="mk-input" style="width:74px" value="1440" aria-label="Ширина">
                    <input class="mk-input" style="width:74px" value="1080" aria-label="Высота">
                    <input class="mk-input" style="width:64px" value="0" aria-label="Частота">
                </div>
                <div class="mk-toolbar" style="margin-bottom:0;">
                    <span class="mk-btn">Проверить</span>
                    <span class="mk-btn mk-btn-primary">Применить</span>
                </div>
            </div>
            <div class="mk-card" style="margin-bottom:0;grid-column: span 2;">
                <div class="mk-card-title">Откат и безопасность</div>
                <div class="mk-kv"><span>Вернуть нативное разрешение</span><span>Ctrl+Alt+F7</span></div>
                <div class="mk-kv"><span>Авто-возврат при закрытии RustClient.exe</span><span>включено</span></div>
            </div>
        </div>`;
    }

    function panelCrosshair() {
        const chips = CROSS_TYPES.map(([id, title]) =>
            `<button type="button" class="mk-chip${crossState.type === id ? ' is-active' : ''}" data-cross-type="${id}">${title}</button>`).join('');
        const swatches = CROSS_COLORS.map((c) =>
            `<button type="button" class="mk-swatch${crossState.color === c ? ' is-active' : ''}" data-cross-color="${c}" style="background:${c}" aria-label="Цвет ${c}"></button>`).join('');
        const sliders = [['Длина линий', 32], ['Толщина', 22], ['Центральный зазор', 30], ['Прозрачность, %', 100]]
            .map(([label, val]) => `<div class="mk-slider"><span>${label}</span><div class="bar"><i style="width:${val}%"></i><b style="left:${val}%"></b></div><span class="val">${val}</span></div>`).join('');
        return `
        <div class="mk-h1">Прицел (Crosshair X Style)</div>
        <div class="mk-sub">Оверлей - отдельное прозрачное click-through окно Windows (Topmost, WS_EX_TRANSPARENT + WS_EX_LAYERED). Не читает память и не взаимодействует с RustClient.exe.</div>
        <div class="mk-cols">
            <div class="mk-card">
                <div class="mk-card-title">Тип прицела</div>
                <div class="mk-chips">${chips}</div>
                <div class="mk-card-title" style="margin-top:12px;">Геометрия</div>
                ${sliders}
                <div class="mk-card-title" style="margin-top:10px;">Цвет прицела</div>
                <div class="mk-swatches">${swatches}</div>
            </div>
            <div>
                <div class="mk-card">
                    <div class="mk-card-title">Превью · фон «Яркое небо»</div>
                    <div class="mk-preview">${previewSvg()}</div>
                    <div class="mk-note">Превью: прицел в центре с учётом смещения. Глобальная горячая клавиша F8 включает и выключает оверлей.</div>
                </div>
                <div class="mk-card" style="margin-bottom:0;">
                    <div class="mk-kv"><span>Экспорт настроек</span><span>SLX1;t=cross;l=8;th=2;g=4…</span></div>
                    <div class="mk-kv"><span>Пресеты</span><span>неограниченно</span></div>
                    <div class="mk-kv"><span>Горячая клавиша</span><span>F8</span></div>
                </div>
            </div>
        </div>`;
    }

    function panelCctv() {
        const dyn = DYNAMIC_TEMPLATES.map((t) => `<button type="button" class="mk-chip" data-copy="${t}">${t}</button>`).join('');
        return `
        <div class="mk-h1">Коды камер (CCTV Station)</div>
        <div class="mk-sub">Все статические коды камер для Computer Station в Rust. Копирование в буфер обмена в один клик.</div>
        <div class="mk-card">
            <div class="mk-toolbar" style="margin-bottom:8px;">
                <input class="mk-input" id="mkCctvSearch" style="flex:1;min-width:180px;" placeholder="Поиск по коду или названию точки…" value="${escapeHtml(cctvQuery)}" aria-label="Поиск кодов камер">
                <span class="mk-mono" style="font-size:11px;color:var(--m-dim)" id="mkCctvCount">Показано: ${cctvFiltered().length} из ${CCTV.length}</span>
            </div>
            <div class="mk-list" id="mkCctvList">${cctvListHtml()}</div>
        </div>
        <div class="mk-card" style="margin-bottom:0;">
            <div class="mk-card-title">Динамические коды: подводные лаборатории и ракетная шахта</div>
            <div class="mk-sub" style="margin-bottom:8px;">Последние 4 цифры генерируются уникально на каждом сервере внутри самой РТ. Нажмите на шаблон, чтобы скопировать его.</div>
            <div class="mk-chips">${dyn}</div>
        </div>`;
    }

    function panelRaid() {
        const targetOpts = RAID_TARGETS.map((t, i) => `<option value="${i}"${i === raid.target ? ' selected' : ''}>${escapeHtml(t)}</option>`).join('');
        const matOpts = RAID_MATS.map((m, i) => `<option value="${i}"${i === raid.mat ? ' selected' : ''}>${escapeHtml(m)}</option>`).join('');
        const resOpts = EXPLOSIVES.map((e, i) => `<option value="${i}"${i === raid.resIdx ? ' selected' : ''}>${escapeHtml(e.name)}</option>`).join('');

        const itemsHtml = raid.items.length
            ? raid.items.map((it, idx) => {
                const hp = RAID_HP[it.target][it.mat];
                return `<div class="mk-list-row"><span>${escapeHtml(RAID_TARGETS[it.target])} · ${escapeHtml(RAID_MATS[it.mat])} ×${it.qty} <span class="mk-mono" style="color:var(--m-dim)">· ${hp} HP</span></span>` +
                    `<button type="button" class="mk-copy" data-raid-remove="${idx}">Убрать</button></div>`;
            }).join('')
            : '<div class="mk-empty">Список пуст. Добавьте первую цель - расчёт появится ниже.</div>';

        const totals = raidTotals();
        const rows = EXPLOSIVES.map((e, i) =>
            `<div class="mk-kv"><span>${escapeHtml(e.name)}</span><span style="color:var(--m-accent);font-weight:600">${raid.items.length ? fmt(totals[i]) : '0'}</span></div>`).join('');

        const ex = EXPLOSIVES[raid.resIdx];
        const cnt = raid.items.length ? totals[raid.resIdx] : 0;
        const resRows = [
            ['Сера', cnt * ex.sulfur], ['Порох', cnt * ex.gunpowder], ['Уголь', cnt * ex.charcoal],
            ['ТНК (ткань)', cnt * ex.cloth], ['Металл', cnt * ex.metal], ['Микросхемы', cnt * ex.circuits]
        ].map(([label, v]) => `<div class="mk-kv"><span>${label}</span><span>${fmt(v)}</span></div>`).join('');

        return `
        <div class="mk-h1">Калькулятор рейда (взрывчатка)</div>
        <div class="mk-sub">Конструктор целей из нескольких позиций: прочность по материалам и расчёт C4, ракет, HV-ракет, сачелей, бобовок и разрывных 5.56 + сводка ресурсов. Попробуйте добавить цель.</div>
        <div class="mk-card">
            <div class="mk-toolbar" style="margin-bottom:0;">
                <select class="mk-select" id="mkRaidTarget" style="width:auto;min-width:190px;" aria-label="Цель">${targetOpts}</select>
                <select class="mk-select" id="mkRaidMat" style="width:auto;min-width:120px;" aria-label="Материал">${matOpts}</select>
                <input class="mk-input" id="mkRaidQty" style="width:56px;" value="${escapeHtml(String(raid.qty))}" inputmode="numeric" aria-label="Количество">
                <button type="button" class="mk-btn mk-btn-primary is-clickable" id="mkRaidAdd">Добавить в список</button>
            </div>
            <div class="mk-list" style="margin-top:10px;">${itemsHtml}</div>
        </div>
        <div class="mk-cols">
            <div class="mk-card">
                <div class="mk-card-title">Необходимая взрывчатка</div>
                ${rows}
            </div>
            <div class="mk-card">
                <div class="mk-card-title">Итоговая сводка ресурсов</div>
                <div class="mk-toolbar" style="margin-bottom:6px;">
                    <span style="font-size:11.5px;color:var(--m-muted)">Считать для:</span>
                    <select class="mk-select" id="mkRaidRes" style="width:auto;min-width:150px;" aria-label="Тип взрывчатки">${resOpts}</select>
                </div>
                ${resRows}
            </div>
        </div>`;
    }

    function geneHtml(str) {
        return str.split('').map((c) => `<span class="${'GYH'.includes(c) ? 'mk-g' : 'mk-x'}">${c}</span>`).join('');
    }

    function panelGenetics() {
        return `
        <div class="mk-h1">Генетика и скрещивание (Crossbreeding)</div>
        <div class="mk-sub">Калькулятор выведения идеальных генов для конопли, ягод, картофеля и тыквы. Вес генов: зелёные G / Y / H - 0.6, красные W / X - 1.0. Цель: <b class="mk-mono" style="color:var(--m-text)">GGGYYY</b>.</div>
        <div class="mk-card">
            <div class="mk-card-title">Мои саженцы (2-6 слотов)</div>
            <div class="mk-kv"><span>Саженец 1</span><span><span class="mk-bed-genes">${geneHtml('GGGGYY')}</span></span></div>
            <div class="mk-kv"><span>Саженец 2</span><span><span class="mk-bed-genes">${geneHtml('GYYYYY')}</span></span></div>
            <div class="mk-kv"><span>Саженец 3</span><span><span class="mk-bed-genes">${geneHtml('GGGYYY')}</span></span></div>
        </div>
        <div class="mk-card" style="margin-bottom:0;">
            <div class="mk-card-title">Лучшая схема · совпадение 100% · стабильность 67%</div>
            <div class="mk-bed">
                <div class="mk-bed-cell is-empty"></div>
                <div class="mk-bed-cell"><span><span class="mk-bed-cap">Саженец 1</span><span class="mk-bed-genes">${geneHtml('GGGGYY')}</span></span></div>
                <div class="mk-bed-cell is-empty"></div>
                <div class="mk-bed-cell"><span><span class="mk-bed-cap">Саженец 2</span><span class="mk-bed-genes">${geneHtml('GYYYYY')}</span></span></div>
                <div class="mk-bed-cell is-center"><span><span class="mk-bed-cap">Потомок</span><span class="mk-bed-genes" style="font-size:14px">${geneHtml('GGGYYY')}</span></span></div>
                <div class="mk-bed-cell"><span><span class="mk-bed-cap">Саженец 3</span><span class="mk-bed-genes">${geneHtml('GGGYYY')}</span></span></div>
                <div class="mk-bed-cell is-empty"></div>
                <div class="mk-bed-cell is-empty"></div>
                <div class="mk-bed-cell is-empty"></div>
            </div>
            <div class="mk-note">Центральный саженец получает комбинацию генов родителей. В приложении перебираются все комбинации из 2-4 родителей и показываются три лучших варианта.</div>
        </div>`;
    }

    function panelSteam() {
        const launch = '-high -cpuCount=6 -exThreads=12 -gc.buffer 2048 -nolog';
        const cleanRows = [
            ['Кэш шейдеров DirectX', '128,4 МБ'],
            ['Кэш NVIDIA', '214,7 МБ'],
            ['Кэш AMD', '36,2 МБ'],
            ['Временные файлы (%temp%)', '1 482,0 МБ'],
            ['Логи и краш-дампы Rust', '54,8 МБ']
        ].map(([title, size]) => `<div class="mk-clean-row"><span>${escapeHtml(title)}</span><span>${size}</span></div>`).join('');

        return `
        <div class="mk-h1">Очистка и Параметры запуска Steam</div>
        <div class="mk-sub">Умный генератор параметров запуска Rust под ваше железо и безопасная очистка кэшей. Строка запуска ниже сформирована для 6 ядер / 12 потоков / 16 ГБ ОЗУ.</div>
        <div class="mk-card">
            <div class="mk-card-title">Параметры запуска Steam под ваше железо</div>
            <div class="mk-sub" style="margin-bottom:6px;">Определено: 6 физических ядер / 12 логических потоков · ОЗУ 16 ГБ → gc.buffer 2048.</div>
            <div class="mk-opt-row">
                <span class="mk-opt"><span class="mk-toggle"></span>Приоритет -high</span>
                <span class="mk-opt"><span class="mk-toggle"></span>Отключить логи -nolog</span>
                <span class="mk-opt"><span class="mk-toggle off"></span>Ручная корректировка потоков</span>
            </div>
            <div class="mk-toolbar" style="margin:10px 0 6px;">
                <input class="mk-input" style="flex:1;min-width:220px;" readonly value="${launch}" aria-label="Строка параметров запуска">
                <button type="button" class="mk-copy" data-copy="${launch}" style="height:30px;padding:0 12px;">Копировать</button>
            </div>
            <div class="mk-note">Безопасная запись в localconfig.vdf: проверка, что Steam закрыт, резервная копия localconfig.vdf.backup и замена старых сломанных параметров.</div>
        </div>
        <div class="mk-card" style="margin-bottom:0;">
            <div class="mk-card-title">Безопасная очистка</div>
            ${cleanRows}
            <div class="mk-note">Очистка завершена. Освобождено: 1 916,1 МБ.</div>
        </div>`;
    }

    /* ============================================================
       Вкладки
       ============================================================ */
    const PANELS = {
        diag: panelDiag,
        config: panelConfig,
        binds: panelBinds,
        stretch: panelStretch,
        crosshair: panelCrosshair,
        cctv: panelCctv,
        raid: panelRaid,
        genetics: panelGenetics,
        tweaks: panelTweaks,
        steam: panelSteam
    };
    const TAB_TITLES = {
        diag: 'Диагностика системы',
        config: 'Конфигуратор Rust',
        binds: 'PvP-бинды',
        stretch: 'Растяг экрана',
        crosshair: 'Прицел',
        cctv: 'Коды камер',
        raid: 'Калькулятор рейда',
        genetics: 'Генетика',
        tweaks: 'Система и Сеть',
        steam: 'Очистка и Steam'
    };

    function bindPanel(key) {
        if (key === 'crosshair') {
            $$('[data-cross-type]', mkContent).forEach((b) => b.addEventListener('click', () => {
                crossState.type = b.dataset.crossType;
                renderTab('crosshair');
                setStatus('Прицел: тип изменён');
            }));
            $$('[data-cross-color]', mkContent).forEach((b) => b.addEventListener('click', () => {
                crossState.color = b.dataset.crossColor;
                renderTab('crosshair');
                setStatus('Прицел: цвет изменён');
            }));
        }
        if (key === 'cctv') {
            const input = $('#mkCctvSearch', mkContent);
            if (input) {
                input.addEventListener('input', () => {
                    cctvQuery = input.value;
                    const list = $('#mkCctvList', mkContent);
                    if (list) list.innerHTML = cctvListHtml();
                    const cnt = $('#mkCctvCount', mkContent);
                    if (cnt) cnt.textContent = 'Показано: ' + cctvFiltered().length + ' из ' + CCTV.length;
                    setStatus('Коды камер: поиск «' + input.value.trim() + '»');
                });
            }
        }
        if (key === 'raid') {
            const t = $('#mkRaidTarget', mkContent);
            const m = $('#mkRaidMat', mkContent);
            const q = $('#mkRaidQty', mkContent);
            const add = $('#mkRaidAdd', mkContent);
            const res = $('#mkRaidRes', mkContent);
            if (t) t.addEventListener('change', () => { raid.target = parseInt(t.value, 10) || 0; });
            if (m) m.addEventListener('change', () => { raid.mat = parseInt(m.value, 10) || 0; });
            if (q) q.addEventListener('input', () => { raid.qty = q.value; });
            if (res) res.addEventListener('change', () => { raid.resIdx = parseInt(res.value, 10) || 0; renderTab('raid'); });
            if (add) add.addEventListener('click', () => {
                const qty = Math.max(1, Math.min(99, parseInt(raid.qty, 10) || 1));
                raid.items.push({ target: raid.target, mat: raid.mat, qty });
                raid.qty = '1';
                renderTab('raid');
                setStatus('Рейд: добавлена цель ' + RAID_TARGETS[raid.target] + ' ×' + qty);
            });
        }
    }

    function renderTab(key) {
        if (!PANELS[key]) return;
        mkContent.innerHTML = PANELS[key]();
        bindPanel(key);
        $$('.mk-nav-item', mkNav).forEach((btn) => btn.classList.toggle('is-active', btn.dataset.tab === key));
        mkContent.scrollTop = 0;
    }

    $$('.mk-nav-item', mkNav).forEach((btn) => btn.addEventListener('click', () => {
        renderTab(btn.dataset.tab);
        setStatus('Раздел: ' + (TAB_TITLES[btn.dataset.tab] || ''));
    }));

    /* Делегирование: копирование и удаление целей рейда */
    mkContent.addEventListener('click', (e) => {
        const copyBtn = e.target.closest('[data-copy]');
        if (copyBtn) {
            const text = copyBtn.dataset.copy;
            copyText(text).then(() => {
                const original = copyBtn.textContent;
                copyBtn.textContent = 'Скопировано';
                setStatus('Скопировано в буфер обмена: ' + text);
                setTimeout(() => { copyBtn.textContent = original; }, 1100);
            });
            return;
        }
        const removeBtn = e.target.closest('[data-raid-remove]');
        if (removeBtn) {
            const idx = parseInt(removeBtn.dataset.raidRemove, 10);
            if (!Number.isNaN(idx) && raid.items[idx]) {
                raid.items.splice(idx, 1);
                renderTab('raid');
                setStatus('Рейд: цель убрана из списка');
            }
        }
    });

    /* Стартовое состояние */
    renderTab('diag');
    setStatus('Готово');
})();
