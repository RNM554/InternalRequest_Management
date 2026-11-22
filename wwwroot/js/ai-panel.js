(function () {
    const NS = 'http://www.w3.org/2000/svg';

    function icon(id) {
        const s = document.createElementNS(NS, 'svg');
        s.setAttribute('class', 'ico');
        const u = document.createElementNS(NS, 'use');
        u.setAttribute('href', '#' + id);
        s.appendChild(u);
        return s;
    }
    function el(tag, cls, text) {
        const e = document.createElement(tag);
        if (cls) e.className = cls;
        if (text != null) e.textContent = text;
        return e;
    }
    // Nút luôn là type=button để không làm gửi nhầm form chứa nó
    function nut(cls, iconId, text) {
        const b = el('button', cls);
        b.type = 'button';
        if (iconId) b.appendChild(icon(iconId));
        b.appendChild(document.createTextNode(text));
        return b;
    }
    // **đậm** thành thẻ strong, còn lại là chữ thường (an toàn, không chèn HTML)
    function inline(parent, text) {
        text.split(/(\*\*[^*]+\*\*)/g).forEach(function (part) {
            if (!part) return;
            if (part.length > 4 && part.indexOf('**') === 0 && part.lastIndexOf('**') === part.length - 2)
                parent.appendChild(el('strong', null, part.slice(2, -2)));
            else
                parent.appendChild(document.createTextNode(part.replace(/\*\*/g, '')));
        });
    }
    function kieuMuc(tieuDe) {
        const t = tieuDe.toLowerCase();
        if (/lưu ý|cảnh báo|rủi ro|chú ý|ưu tiên|thiếu/.test(t)) return ['warn', 'i-alert'];
        if (/gợi ý|đề xuất|khuyến nghị|hành động/.test(t)) return ['tip', 'i-check'];
        if (/tóm tắt|nhận định|nhận xét|tổng quan/.test(t)) return ['info', 'i-eye'];
        return ['plain', 'i-file'];
    }

    // Biến văn bản AI trả về thành các mục có màu
    function render(container, text, macDinh) {
        container.innerHTML = '';
        let sec = null, list = null;

        function moMuc(tieuDe) {
            const k = kieuMuc(tieuDe);
            sec = el('div', 'ai-sec ' + k[0]);
            const h = el('div', 'ai-sec-h');
            const dot = el('span', 'dot');
            dot.appendChild(icon(k[1]));
            h.appendChild(dot);
            h.appendChild(el('span', null, tieuDe));
            sec.appendChild(h);
            container.appendChild(sec);
            list = null;
        }
        function dich() {
            if (!sec) moMuc(macDinh || 'Nhận xét');
            return sec;
        }

        String(text || '').replace(/\r/g, '').split('\n').forEach(function (raw) {
            const line = raw.trim();
            if (!line) { list = null; return; }
            if (/^\**\s*phần\s*\d+/i.test(line) && line.length <= 30) return; // bỏ dòng "Phần 1:" thừa

            // Tiêu đề mục: "1) Tóm tắt:", "**Gợi ý:**", hoặc dòng ngắn kết thúc bằng dấu hai chấm
            let m = line.match(/^(?:\*\*)?\s*\d+[\)\.]\s*([^:*]{2,45}?)\s*(?:\*\*)?\s*:\s*(?:\*\*)?\s*(.*)$/);
            if (!m) m = line.match(/^\*\*([^:*]{2,45}?):?\*\*\s*:?\s*(.*)$/);
            if (!m && line.length <= 45 && /:$/.test(line)) m = [line, line.replace(/:$/, '').replace(/\*\*/g, '').trim(), ''];
            if (m) {
                moMuc(m[1].trim());
                if (m[2] && m[2].trim()) {
                    const p = el('p', 'ai-p');
                    inline(p, m[2].trim());
                    sec.appendChild(p);
                }
                return;
            }

            const b = line.match(/^[-*•]\s+(.*)$/);
            if (b) {
                const s = dich();
                if (/không phát hiện điểm bất thường|đã khá đầy đủ/i.test(b[1])) {
                    const ok = el('div', 'ai-ok');
                    ok.appendChild(icon('i-check'));
                    ok.appendChild(el('span', null, b[1].replace(/\*\*/g, '')));
                    s.appendChild(ok);
                    list = null;
                    return;
                }
                if (!list) { list = el('ul', 'ai-list'); s.appendChild(list); }
                const li = el('li');
                inline(li, b[1]);
                list.appendChild(li);
                return;
            }

            list = null;
            const s = dich();
            if (/không phát hiện điểm bất thường|đã khá đầy đủ/i.test(line)) {
                const ok = el('div', 'ai-ok');
                ok.appendChild(icon('i-check'));
                ok.appendChild(el('span', null, line.replace(/\*\*/g, '')));
                s.appendChild(ok);
            } else {
                const p = el('p', 'ai-p');
                inline(p, line);
                s.appendChild(p);
            }
        });

        if (!container.children.length) container.appendChild(el('p', 'ai-p', String(text || '')));
    }

    /*
     * AiPanel.mount(id, fetcher, opts)
     *   fetcher: hàm async trả về { ok, text, suggest? }
     *   opts.dangChay: câu hiện khi đang chờ
     *   opts.macDinh : tên mục mặc định khi AI không có tiêu đề
     *   opts.onUse   : hàm gọi khi bấm "Dùng nội dung này" (chỉ khi có suggest)
     */
    function mount(id, fetcher, opts) {
        opts = opts || {};
        const root = document.getElementById(id);
        if (!root) return;
        const chay = root.querySelector('[data-ai="run"]');
        const chu = root.querySelector('.ai-btn-text');
        const body = root.querySelector('.ai-body');

        async function run() {
            chay.disabled = true;
            body.hidden = false;
            body.innerHTML = '';

            const ld = el('div', 'ai-loading');
            const th = el('div', 'ai-think');
            const dots = el('span', 'ai-dots');
            dots.append(el('span'), el('span'), el('span'));
            th.append(dots, el('span', null, opts.dangChay || 'AI đang phân tích...'));
            ld.appendChild(th);
            [92, 78, 60].forEach(function (w) {
                const s = el('div', 'ai-skel');
                s.style.width = w + '%';
                ld.appendChild(s);
            });
            body.appendChild(ld);

            let kq;
            try { kq = await fetcher(); }
            catch (e) { kq = { ok: false, text: 'Hiện chưa dùng được trợ lý AI.' }; }
            body.innerHTML = '';

            if (!kq || !kq.ok) {
                const er = el('div', 'ai-err');
                er.appendChild(icon('i-alert'));
                const t = el('div');
                t.appendChild(el('div', null, (kq && kq.text) || 'Hiện chưa dùng được trợ lý AI.'));
                const lai = nut('ai-link', 'i-refresh', 'Thử lại');
                lai.style.marginTop = '6px';
                lai.addEventListener('click', run);
                t.appendChild(lai);
                er.appendChild(t);
                body.appendChild(er);
            } else {
                const kqEl = el('div');
                render(kqEl, kq.text, opts.macDinh);
                body.appendChild(kqEl);

                if (kq.suggest) {
                    const sg = el('div', 'ai-suggest');
                    sg.appendChild(el('div', 'ai-suggest-h', 'Nội dung gợi ý'));
                    sg.appendChild(el('div', 'ai-suggest-t', kq.suggest));
                    if (opts.onUse) {
                        const dung = nut('btn btn-sm btn-success mt-2', null, 'Dùng nội dung này');
                        dung.addEventListener('click', function () { opts.onUse(kq.suggest); });
                        sg.appendChild(dung);
                        const gc = el('span', 'text-muted small ms-2', 'Nhớ thay các chỗ trong [ngoặc vuông] bằng thông tin thật.');
                        sg.appendChild(gc);
                    }
                    body.appendChild(sg);
                }

                const ft = el('div', 'ai-foot');
                const gio = new Date().toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
                ft.appendChild(el('span', null, 'Phân tích lúc ' + gio + ' · Do AI tạo, chỉ mang tính tham khảo'));
                ft.appendChild(el('span', 'sp'));
                const cp = nut('ai-link', 'i-copy', 'Sao chép');
                cp.addEventListener('click', async function () {
                    const noiDung = kq.text + (kq.suggest ? '\n\n' + kq.suggest : '');
                    try {
                        await navigator.clipboard.writeText(noiDung);
                        cp.lastChild.textContent = 'Đã sao chép';
                    } catch (e) {
                        cp.lastChild.textContent = 'Không sao chép được';
                    }
                    setTimeout(function () { cp.lastChild.textContent = 'Sao chép'; }, 1800);
                });
                ft.appendChild(cp);
                body.appendChild(ft);
            }

            chay.disabled = false;
            chu.textContent = 'Phân tích lại';
        }

        chay.addEventListener('click', run);
    }

    window.AiPanel = { mount: mount };
})();