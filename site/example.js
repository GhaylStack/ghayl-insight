// All illustrations use fixed examples. Never read workspace records or store choices.
(() => {
  const lab = document.querySelector(".lab");
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const tone = "var(--tone)", bg = "var(--paper)", panel = "var(--panel)";
  const line = "var(--line)", ink = "var(--ink)", sub = "var(--sub)";
  const rect = (x, y, w, h, fill, r = 6, stroke = "none", opacity = 1) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const path = (d, stroke = tone, width = 2, fill = "none", dash = "", opacity = 1) =>
    `<path d="${d}" stroke="${stroke}" stroke-width="${width}" fill="${fill}" stroke-dasharray="${dash}" opacity="${opacity}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const dot = (x, y, r, fill = tone, stroke = "none", opacity = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const label = (x, y, value, cls = "") =>
    `<text x="${x}" y="${y}" class="${cls}" text-anchor="middle" direction="${/[\u0600-\u06ff]/.test(value) ? "rtl" : "ltr"}">${value}</text>`;
  const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join("");
  const scenarios = [t("Muscat","مسقط"),t("Both regions","المنطقتان"),t("Dhofar","ظفار")];
  function illustrate(i) {
    // Amounts are integer baisa. The source example also includes an excluded draft.
    const rows = [1250, 500, 9000];
    const posted = rows.map((amount,k) => k !== 2 && (i===1 || (i===0 ? k===0 : k===1)) ? amount : 0);
    const sum = posted[0]+posted[1];
    const bars = [t("Muscat","مسقط"),t("Dhofar","ظفار")].map((region,k) => {
      const y=95+k*89;
      return label(90,y+6,region) + rect(158,y-16,270,32,bg,6,line) +
        rect(158,y-16,270*rows[k]/1500,32,tone,6,"none",posted[k]?1:.13) +
        label(478,y+6,(rows[k]/1000).toFixed(3),posted[k]?"number bright":"number");
    }).join("");
    return [repeat(7,k=>path(`M${158+45*k} 52V224`,line,1)) +
      label(282,35,t("Posted sales","المبيعات المرحّلة")) + label(478,35,"OMR","number") +
      bars + path("M37 226H503",line,1)+
      label(270,260,t("Draft excluded   /   9.000 OMR","المسودة المستبعدة   /   ٩٫٠٠٠ ريال"),"muted"),
      t(`Total OMR ${(sum/1000).toFixed(3)}.`,`الإجمالي ${(sum/1000).toFixed(3)} ريال عُماني.`),
      t("Only posted rows count. The source amounts are in baisa, with 1,000 baisa to the rial.",
        "يُحسب الإجمالي من الصفوف المرحّلة فقط. المبالغ بالبيسة، وكل ألف بيسة تساوي ريالًا.")];
  }
  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    choices.append(b);
    return b;
  });
  function select(index) {
    const [drawing, title, detail] = illustrate(index);
    view.innerHTML = `<svg class="play" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  select(1);
  lab.hidden = false;
})();
