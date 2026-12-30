// Small helpers that only a web page can do. Unity calls these from Web.cs.
mergeInto(LibraryManager.library, {
  DaraceAsk: function (title, value, max, code) {
    window.daraceAsk(UTF8ToString(title), UTF8ToString(value), max, !!code, function (v) { SendMessage('Darace', 'OnAsked', v === null ? '\n' : v); });
  },
  DaraceShare: function (ptr, len, text) {
    window.daraceShare(new Blob([HEAPU8.slice(ptr, ptr + len)], { type: 'image/png' }), UTF8ToString(text));
  },
  DaraceBuzz: function (ms) { if (navigator.vibrate) navigator.vibrate(ms); },
  DaraceSharpness: function (most) { Module.devicePixelRatio = Math.min(window.devicePixelRatio || 1, most); },
  DaraceStage: function (text, failed) { if (window.daraceStage) window.daraceStage(UTF8ToString(text), !!failed); },
  DaraceReady: function () { if (window.daraceReady) window.daraceReady(); }
});
