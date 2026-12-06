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
      }
      if (typeof fetch === "function" && typeof window !== "undefined" && window.location && window.location.protocol !== "file:") {
        fetch("/__portable_save", {
          method: "POST",
          headers: { "Content-Type": "application/json; charset=utf-8" },
          body: json,
          keepalive: true
        }).catch(function () {});
      }
    } catch (e) {}
  },

  PortableSave_Delete: function () {
    try {
      if (typeof window !== "undefined") {
        window.__ccPortableSave = "";
      }
      if (typeof fetch === "function" && typeof window !== "undefined" && window.location && window.location.protocol !== "file:") {
        fetch("/__portable_save", {
          method: "DELETE",
          keepalive: true
        }).catch(function () {});
      }
    } catch (e) {}
  }
});
