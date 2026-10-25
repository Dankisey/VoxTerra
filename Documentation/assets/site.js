(() => {
  const groups = [
    ["РќР°С‡Р°Р»Рѕ", [
      ["index.html", "РћР±Р·РѕСЂ"],
      ["architecture.html", "РђСЂС…РёС‚РµРєС‚СѓСЂР°"],
      ["project-map.html", "РљР°СЂС‚Р° РїСЂРѕРµРєС‚Р°"]
    ]],
    ["РљР°Рє СЂР°Р±РѕС‚Р°РµС‚ РёРіСЂР°", [
      ["ecs.html", "ECS Рё СЃСѓС‰РЅРѕСЃС‚Рё"],
      ["networking.html", "FishNet Рё СЃРёРЅС…СЂРѕРЅРёР·Р°С†РёСЏ"],
      ["replication.html", "Р РµРїР»РёРєР°С†РёСЏ РєРѕРјРїРѕРЅРµРЅС‚РѕРІ"],
      ["server.html", "РЎРµСЂРІРµСЂ"],
      ["client.html", "РљР»РёРµРЅС‚ Рё РѕС‚РѕР±СЂР°Р¶РµРЅРёРµ"],
      ["world.html", "Р’РѕРєСЃРµР»СЊРЅС‹Р№ РјРёСЂ"],
      ["combat.html", "Р‘РѕР№"]
    ]],
    ["РЎРІСЏР·Рё Рё СЃРїСЂР°РІРєР°", [
      ["debugging.html", "РћС‚Р»Р°РґРєР° Рё СЃРѕС‡РµС‚Р°РЅРёСЏ"],
      ["flows.html", "РЎРєРІРѕР·РЅС‹Рµ РїСЂРѕС†РµСЃСЃС‹"],
      ["adding-feature.html", "РЈСЃС‚СЂРѕР№СЃС‚РІРѕ С„РёС‡Рё"],
      ["decisions.html", "РџСЂРёРЅСЏС‚С‹Рµ СЂРµС€РµРЅРёСЏ"],
      ["glossary.html", "РЎР»РѕРІР°СЂСЊ"],
      ["maintenance.html", "Рћ СЃРїСЂР°РІРѕС‡РЅРёРєРµ"]
    ]]
  ];

  const current = location.pathname.split("/").pop() || "index.html";
  const nav = document.querySelector("#site-nav");

  if (nav) {
    nav.className = "site-nav";
    nav.innerHTML = groups.map(([title, links]) => `
      <section class="nav-group">
        <p class="nav-group-title">${title}</p>
        ${links.map(([href, label]) => `<a href="${href}"${href === current ? ' aria-current="page"' : ""}>${label}</a>`).join("")}
      </section>
    `).join("");
  }

  document.querySelectorAll("[data-updated]").forEach(node => {
    node.textContent = "26 октября 2026";
  });
})();
