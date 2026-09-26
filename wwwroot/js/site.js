const sidebar = document.getElementById("appSidebar");
const desktopLayout = window.matchMedia("(min-width: 768px)");

desktopLayout.addEventListener("change", (event) => {
  if (event.matches && sidebar && window.bootstrap) {
    window.bootstrap.Offcanvas.getInstance(sidebar)?.hide();
  }
});
