(() => {
  const groups = [
    ["Начало", [
      ["index.html", "Обзор"],
      ["architecture.html", "Архитектура"],
      ["project-map.html", "Карта проекта"]
    ]],
    ["Runtime", [
      ["ecs.html", "ECS и сущности"],
      ["networking.html", "FishNet и синхронизация"],
      ["server.html", "Сервер"],
      ["client.html", "Клиент и отображение"],
      ["world.html", "Воксельный мир"],
      ["combat.html", "Бой"]
    ]],
    ["Практика", [
      ["flows.html", "Сквозные процессы"],
      ["adding-feature.html", "Как добавить фичу"],
      ["decisions.html", "Принятые решения"],
      ["glossary.html", "Словарь"],
      ["maintenance.html", "Поддержка документации"]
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
    node.textContent = "25 сентября 2026";
  });
})();
