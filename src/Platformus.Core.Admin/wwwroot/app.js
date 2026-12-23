// The color theme is applied as soon as the script is loaded (before Blazor renders anything), so the page doesn't flash.
// The theme is "light", "dark", or "auto" (follows the system settings).
function getTheme() {
  try {
    return localStorage.getItem("theme") ?? "auto";
  } catch {
    return "auto";
  }
}

function setTheme(theme) {
  try {
    localStorage.setItem("theme", theme);
  } catch {
    // The theme just isn't remembered if the storage isn't available.
  }

  applyTheme(theme);
}

function applyTheme(theme) {
  const isDark = theme === "dark" || (theme === "auto" && window.matchMedia("(prefers-color-scheme: dark)").matches);

  document.documentElement.setAttribute("data-bs-theme", isDark ? "dark" : "light");
}

applyTheme(getTheme());
window.matchMedia("(prefers-color-scheme: dark)").addEventListener("change", () => applyTheme(getTheme()));

// Keeps the width of the page scrollbar (0 if the page isn't scrolled) in the --scrollbar-width variable, so the page
// is padded by it when the scrollbar is hidden under the side panels and the dialogs (see app.css). It's measured when
// the page changes its size (e.g. the scrollbar appears), but not while the scrollbar is hidden.
function keepScrollbarWidth() {
  const html = document.documentElement;

  if (getComputedStyle(html).overflowY !== "hidden")
    html.style.setProperty("--scrollbar-width", `${window.innerWidth - html.clientWidth}px`);
}

new ResizeObserver(keepScrollbarWidth).observe(document.documentElement);

// Initializes the select (see Select.razor): when its list is shown, it's as wide as the select, and the selected
// option is scrolled to the middle and focused. The arrows open the list at the selected option too, the focus returns
// to the select once an option is clicked, and an option is found by typing its first letters (it's selected if the
// list is closed, as in the lists of the browsers).
function initializeSelect(element) {
  const toggle = element.querySelector('[data-bs-toggle="dropdown"]');
  const menu = element.querySelector(".dropdown-menu");
  const list = element.querySelector(".select-items");
  let typedText = "";
  let typingTimeout;

  element.addEventListener("show.bs.dropdown", () => {
    menu.style.minWidth = `${toggle.offsetWidth}px`;
  });

  element.addEventListener("shown.bs.dropdown", () => {
    const item = list.querySelector(".active") ?? list.querySelector(".dropdown-item");

    if (!item)
      return;

    list.scrollTop = item.offsetTop - (list.clientHeight - item.offsetHeight) / 2;

    // It's focused after Bootstrap focuses the first (or the last) option when the list is opened by the arrows.
    setTimeout(() => item.focus({ preventScroll: true }));
  });

  // Bootstrap returns the focus to the toggle after Escape only.
  element.addEventListener("hide.bs.dropdown", () => {
    if (menu.contains(document.activeElement))
      toggle.focus();
  });

  element.addEventListener("keydown", (event) => {
    if (event.key.length !== 1 || event.ctrlKey || event.altKey || event.metaKey || (event.key === " " && typedText === ""))
      return;

    clearTimeout(typingTimeout);
    typingTimeout = setTimeout(() => typedText = "", 1000);
    typedText += event.key.toLowerCase();

    const items = [...list.querySelectorAll(".dropdown-item")];
    const isShown = menu.classList.contains("show");
    const current = isShown ? document.activeElement : list.querySelector(".active");

    // The same letter typed again moves to the next option starting with it, as the first one, and the other letters
    // refine the current option.
    const text = [...typedText].every(c => c === typedText[0]) ? typedText[0] : typedText;
    const start = items.indexOf(current) + (text.length === 1 ? 1 : 0);
    const item = [...items.slice(start), ...items.slice(0, start)].find(i => i.textContent.trim().toLowerCase().startsWith(text));

    // The space of the typed text doesn't select the focused option even if nothing is found.
    event.preventDefault();

    if (!item)
      return;

    if (isShown)
      item.focus();

    else item.click();
  });
}

// Initializes the date selector (see DateSelector.razor): when its dropdown is shown, the selected hour and minute are
// scrolled to the middle of their columns.
function initializeDateSelector(element) {
  element.addEventListener("shown.bs.dropdown", () => {
    for (const column of element.querySelectorAll(".time-list-column")) {
      const item = column.querySelector(".active");

      if (item)
        column.scrollTop = item.offsetTop - column.offsetTop - (column.clientHeight - item.offsetHeight) / 2;
    }
  });
}

// Hides the dropdown of the element (e.g. once a date is selected in the date selector).
function hideDropdown(element) {
  const toggle = element.querySelector('[data-bs-toggle="dropdown"]');

  if (toggle)
    bootstrap.Dropdown.getOrCreateInstance(toggle).hide();
}

// Makes the children of the element (e.g. the rows of a table body) sortable by dragging (see SortableList.razor and
// SortableTableBody.razor).
function initializeSortable(element, handle, dotNetHelper) {
  return Sortable.create(element, {
    animation: 150,
    handle: handle,
    onUpdate: (event) => {
      // Blazor owns the DOM, so it is returned to the original state and the items are re-rendered in the new order.
      event.item.remove();
      event.from.insertBefore(event.item, event.from.children[event.oldIndex] ?? null);
      dotNetHelper.invokeMethodAsync("OnUpdateAsync", event.oldIndex, event.newIndex);
    }
  });
}

// Saves the text as a file (e.g. an exported data model), as the browser saves a downloaded one.
function downloadFile(fileName, contentType, content) {
  const url = URL.createObjectURL(new Blob([content], { type: contentType }));
  const link = document.createElement("a");

  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}
