/* Trình xem đồng hồ: chuyển giữa các ảnh chụp nhiều góc, vuốt, phóng to.
   Ảnh nằm trong wwwroot/images/goc/{MaMau}/, tên ảnh trong thong-tin.json. */
(() => {
    "use strict";

    const gioiHan = (v, min, max) => Math.max(min, Math.min(max, v));
    const tao = (the, lop, chu) => {
        const e = document.createElement(the);
        e.className = lop;
        if (chu) e.textContent = chu;
        return e;
    };

    function taoTrinhXem(khung, anh) {
        const thanh = tao("div", "viewer-thumbs");
        thanh.setAttribute("role", "group");
        thanh.setAttribute("aria-label", "Chọn góc chụp");
        khung.after(thanh);
        khung.classList.add("viewer-stage");
        khung.tabIndex = 0;
        khung.setAttribute("aria-label", "Ảnh đồng hồ. Dùng phím mũi tên trái phải để đổi góc chụp.");
        anh.draggable = false;

        const muiTen = (lop, kyHieu, nhan, buoc) => {
            const nut = tao("button", `viewer-arrow ${lop} quiet`, kyHieu);
            nut.type = "button";
            nut.setAttribute("aria-label", nhan);
            nut.addEventListener("click", () => hien(chon + buoc));
            return nut;
        };
        const truoc = muiTen("truoc", "‹", "Ảnh trước", -1);
        const sau = muiTen("sau", "›", "Ảnh tiếp theo", 1);
        const dem = tao("span", "viewer-count");
        khung.append(truoc, sau, dem);

        let ds = [];
        let chon = 0;
        let phong = false;
        let keo = null;

        const bo = () => {
            phong = false;
            khung.classList.remove("is-zoomed");
            anh.style.transform = "";
            anh.style.transformOrigin = "";
        };

        const hien = i => {
            chon = (i + ds.length) % ds.length;
            const muc = ds[chon];
            bo();
            khung.classList.toggle("is-photo", muc.that);
            if (anh.getAttribute("src") !== muc.src) anh.setAttribute("src", muc.src);
            [...thanh.children].forEach((nut, n) => nut.setAttribute("aria-pressed", String(n === chon)));
            thanh.children[chon]?.scrollIntoView({ block: "nearest", inline: "nearest" });
            dem.textContent = `${chon + 1} / ${ds.length}`;
        };

        const nap = (src, anhThat) => {
            ds = [{ src, ten: "Ảnh minh họa", that: false }].concat(anhThat.map(a => ({ ...a, that: true })));
            const motAnh = ds.length < 2;
            truoc.hidden = sau.hidden = dem.hidden = thanh.hidden = motAnh;
            thanh.replaceChildren(...ds.map((muc, n) => {
                const nut = tao("button", "viewer-thumb quiet");
                nut.type = "button";
                nut.title = muc.ten;
                nut.setAttribute("aria-label", muc.ten);
                const hinh = document.createElement("img");
                hinh.src = muc.src;
                hinh.alt = "";
                hinh.loading = "lazy";
                nut.append(hinh);
                nut.addEventListener("click", () => hien(n));
                return nut;
            }));
            hien(0);
        };

        const phongTai = e => {
            const r = khung.getBoundingClientRect();
            const x = gioiHan((e.clientX - r.left) / r.width * 100, 0, 100);
            const y = gioiHan((e.clientY - r.top) / r.height * 100, 0, 100);
            anh.style.transformOrigin = `${x}% ${y}%`;
            anh.style.transform = "scale(2.4)";
        };

        khung.addEventListener("pointerdown", e => {
            if (e.button !== 0 || e.target.closest("button")) return;
            keo = { id: e.pointerId, x: e.clientX, y: e.clientY };
            khung.setPointerCapture(e.pointerId);
        });
        khung.addEventListener("pointermove", e => { if (phong) phongTai(e); });
        khung.addEventListener("pointerup", e => {
            if (!keo || e.pointerId !== keo.id) return;
            const dx = e.clientX - keo.x, dy = e.clientY - keo.y;
            keo = null;
            // Vuốt ngang để đổi ảnh, chạm tại chỗ để phóng to hoặc thu lại
            if (!phong && Math.abs(dx) > 40 && Math.abs(dx) > Math.abs(dy)) { hien(chon + (dx < 0 ? 1 : -1)); return; }
            if (Math.abs(dx) + Math.abs(dy) > 8) return;
            if (phong) { bo(); return; }
            phong = true;
            khung.classList.add("is-zoomed");
            phongTai(e);
        });
        khung.addEventListener("pointercancel", () => { keo = null; });
        khung.addEventListener("keydown", e => {
            if (e.key === "ArrowRight") hien(chon + 1);
            else if (e.key === "ArrowLeft") hien(chon - 1);
            else if (e.key === "Escape" && phong) bo();
            else return;
            e.preventDefault();
        });

        return { nap, laAnhCuaTrinhXem: src => ds.some(m => m.src === src) };
    }

    const docDanhSach = chuoi => {
        try { return JSON.parse(chuoi || "[]"); } catch { return []; }
    };

    // Trang chi tiết sản phẩm
    document.querySelectorAll("[data-viewer]").forEach(hop => {
        const khung = hop.querySelector(".photo");
        const anh = khung?.querySelector("img");
        if (anh) taoTrinhXem(khung, anh).nap(anh.getAttribute("src"), docDanhSach(hop.dataset.angles));
    });

    // Hộp hồ sơ kỹ thuật: ảnh được customer.js thay mỗi lần mở một mẫu khác
    const anhHoSo = document.getElementById("dossier-image");
    const khungHoSo = document.getElementById("dossier-caliber-frame");
    if (anhHoSo && khungHoSo) {
        let anhThat = [];
        const trinhXem = taoTrinhXem(khungHoSo, anhHoSo);
        document.addEventListener("click", e => {
            const nut = e.target.closest("[data-dossier-open]");
            if (!nut) return;
            const the = nut.closest("[data-dossier-source]");
            anhThat = docDanhSach(the?.dataset.angles);
            trinhXem.nap(the?.dataset.watchImage || "/images/watch.svg", anhThat);
        });
        new MutationObserver(() => {
            const src = anhHoSo.getAttribute("src");
            if (!trinhXem.laAnhCuaTrinhXem(src)) trinhXem.nap(src, anhThat);
        }).observe(anhHoSo, { attributes: true, attributeFilter: ["src"] });
    }
})();
