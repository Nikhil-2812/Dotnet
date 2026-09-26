const sidebar = document.getElementById("appSidebar");
const desktopLayout = window.matchMedia("(min-width: 768px)");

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
});
