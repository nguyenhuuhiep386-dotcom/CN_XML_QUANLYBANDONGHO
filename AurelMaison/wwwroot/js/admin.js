/* Khu làm việc: menu trượt trên màn hình hẹp, nhãn cho bảng dạng thẻ, định dạng ô giá. */
(() => {
    "use strict";

    document.body.classList.add("co-js");
    const nutMenu = document.querySelector(".am-nut-menu");
    const datMenu = mo => {
        document.body.classList.toggle("mo-menu", mo);
        nutMenu?.setAttribute("aria-expanded", String(mo));
    };
    nutMenu?.addEventListener("click", () => datMenu(!document.body.classList.contains("mo-menu")));
    document.querySelector(".am-man")?.addEventListener("click", () => datMenu(false));
    document.addEventListener("keydown", e => { if (e.key === "Escape") datMenu(false); });

    // Trên điện thoại mỗi dòng bảng thành một thẻ, tên cột lấy từ hàng tiêu đề
    document.querySelectorAll(".am-bang, .staff table").forEach(bang => {
        const tenCot = [...bang.querySelectorAll("thead th")].map(th => th.textContent.trim());
        bang.querySelectorAll("tbody tr").forEach(tr => [...tr.cells].forEach((td, i) => {
            if (tenCot[i] && !td.matches(".thao-tac, .trong")) td.dataset.label = tenCot[i];
        }));
    });

    // Ô tiền: chỉ giữ chữ số và chấm mỗi ba số, ví dụ 285.000.000
    document.querySelectorAll("input[data-tien]").forEach(o => {
        o.addEventListener("input", () => {
            const truocConTro = o.value.slice(0, o.selectionStart).replace(/\D/g, "").length;
            const so = o.value.replace(/\D/g, "").replace(/^0+(?=\d)/, "");
            o.value = so.replace(/\B(?=(\d{3})+(?!\d))/g, ".");
            // Đặt lại con trỏ sau đúng số chữ số đã đứng trước nó
            let viTri = 0;
            for (let dem = 0; viTri < o.value.length && dem < truocConTro; viTri++) {
                if (/\d/.test(o.value[viTri])) dem++;
            }
            o.setSelectionRange(viTri, viTri);
        });
    });
})();
