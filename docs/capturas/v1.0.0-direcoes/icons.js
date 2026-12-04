const ICONS = {
  mark: '<svg class="mark" viewBox="0 0 16 16"><rect x=".5" y=".5" width="15" height="15" rx="4" fill="#2a2a2a"/><circle cx="8" cy="8" r="4.25" fill="none" stroke="#fff" stroke-width="1.5"/><circle cx="12.5" cy="3.5" r="1.5" fill="#3ecf8e"/></svg>',
  freeze: '<svg class="icon" viewBox="0 0 20 20"><path d="M5 5h10v10H5Z"/></svg>',
  off: '<svg class="icon" viewBox="0 0 20 20"><path d="M5 4h3.5v12H5Z M11.5 4H15v12h-3.5Z"/></svg>',
  swap: '<svg class="icon" viewBox="0 0 20 20"><path d="M3 6h9.6L10.3 3.7l1.4-1.4L16.4 7l-4.7 4.7-1.4-1.4L12.6 8H3Z M17 14H7.4l2.3 2.3-1.4 1.4L3.6 13l4.7-4.7 1.4 1.4L7.4 12H17Z"/></svg>',
  play: '<svg class="icon" viewBox="0 0 20 20"><path d="M6 4l10 6-10 6Z"/></svg>',
  unplug: '<svg class="icon" viewBox="0 0 20 20"><path d="M4 4.6 5.4 3.2l11.4 11.4-1.4 1.4Z M7 6h2v2.6L7 6.6Z M11 6h2v4l-2-2Z M6 9h1.6L13 14.4V15h-2v2H9v-2a3 3 0 0 1-3-3Z"/></svg>',
  cam: '<svg class="icon" viewBox="0 0 20 20"><path fill-rule="evenodd" d="M3 6h3l1.5-2h5L14 6h3a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1Z M10 8a3 3 0 1 0 0 6a3 3 0 1 0 0-6Z"/></svg>',
  gear: '<svg class="icon" viewBox="0 0 20 20"><path d="M3 5h14v2H3Z M3 13h14v2H3Z M6 3h2.5v6H6Z M11.5 11H14v6h-2.5Z"/></svg>',
  caption: '<span><svg viewBox="0 0 10 10"><path fill="currentColor" d="M0 5h10v1H0Z"/></svg></span><span><svg viewBox="0 0 10 10"><path fill="currentColor" fill-rule="evenodd" d="M0 0h10v10H0Z M1 1v8h8V1Z"/></svg></span><span><svg viewBox="0 0 10 10"><path fill="currentColor" d="M.7 0 5 4.3 9.3 0l.7.7L5.7 5l4.3 4.3-.7.7L5 5.7.7 10 0 9.3 4.3 5 0 .7Z"/></svg></span>',
};
document.querySelectorAll("[data-icon]").forEach((node) => { node.innerHTML = ICONS[node.dataset.icon] + node.innerHTML; });
