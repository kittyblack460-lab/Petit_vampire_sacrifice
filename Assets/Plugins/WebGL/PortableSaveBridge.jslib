mergeInto(LibraryManager.library, {
  PortableSave_GetInitial: function () {
    var str = "";
    try {
      if (typeof window !== "undefined" && typeof window.__ccPortableSave === "string") {
        str = window.__ccPortableSave;
      }
    } catch (e) {
      str = "";
    }
    var bufferSize = lengthBytesUTF8(str) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(str, buffer, bufferSize);
    return buffer;
  },

  PortableSave_Write: function (jsonPtr) {
    try {
      var json = UTF8ToString(jsonPtr);
      if (typeof window !== "undefined") {
        window.__ccPortableSave = json;
        window.__ccPortableSaveDirty = true;
      }
      if (typeof fetch === "function" && typeof window !== "undefined" && window.location && window.location.protocol !== "file:") {
        var prev = window.__ccPortableSaveQueue || Promise.resolve();
        window.__ccPortableSaveQueue = prev.then(function () {
          return fetch("/__portable_save", {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=utf-8" },
            body: json,
            keepalive: true
          }).then(function (res) {
            if (res && res.ok && window.__ccPortableSave === json) {
              window.__ccPortableSaveDirty = false;
            }
          }).catch(function () {});
        });
      }
    } catch (e) {}
  },

  PortableSave_Delete: function () {
    try {
      if (typeof window !== "undefined") {
        window.__ccPortableSave = "";
        window.__ccPortableSaveDirty = false;
      }
      if (typeof fetch === "function" && typeof window !== "undefined" && window.location && window.location.protocol !== "file:") {
        var prev = window.__ccPortableSaveQueue || Promise.resolve();
        window.__ccPortableSaveQueue = prev.then(function () {
          return fetch("/__portable_save", {
            method: "DELETE",
            keepalive: true
          }).catch(function () {});
        });
      }
    } catch (e) {}
  }
});
