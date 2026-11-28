const sidebar = document.getElementById("appSidebar");
const appShell = sidebar?.closest(".app-shell");
const sidebarToggle = document.getElementById("sidebarToggle");
const desktopLayout = window.matchMedia("(min-width: 768px)");

function updateSidebarToggle() {
  if (!sidebar || !appShell || !sidebarToggle) {
    return;
  }

  const isExpanded = desktopLayout.matches
    ? !appShell.classList.contains("sidebar-collapsed")
    : sidebar.classList.contains("show");

  sidebarToggle.setAttribute("aria-expanded", String(isExpanded));
  sidebarToggle.setAttribute("aria-label", isExpanded ? "Hide navigation" : "Show navigation");
}

sidebarToggle?.addEventListener("click", () => {
  if (desktopLayout.matches) {
    appShell?.classList.toggle("sidebar-collapsed");
    updateSidebarToggle();
    return;
  }

  if (sidebar && window.bootstrap) {
    window.bootstrap.Offcanvas.getOrCreateInstance(sidebar).toggle();
  }
});

sidebar?.addEventListener("shown.bs.offcanvas", updateSidebarToggle);
sidebar?.addEventListener("hidden.bs.offcanvas", updateSidebarToggle);

sidebar?.addEventListener("click", (event) => {
  if (
    desktopLayout.matches ||
    !(event.target instanceof Element) ||
    !event.target.closest("a[href]")
  ) {
    return;
  }

  window.bootstrap?.Offcanvas.getInstance(sidebar)?.hide();
});

desktopLayout.addEventListener("change", (event) => {
  if (event.matches && sidebar && window.bootstrap) {
    window.bootstrap.Offcanvas.getInstance(sidebar)?.hide();
  }

  updateSidebarToggle();
});

updateSidebarToggle();
