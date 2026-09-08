mergeInto(LibraryManager.library, {
  AdilishaBridge_ReadContext: function () {
    var out = "";
    try {
      var params = new URLSearchParams(window.location.search);
      var ctx = {
        userId: params.get("uid") || "",
        token: params.get("token") || "",
        locale: params.get("locale") || "en",
        returnUrl: params.get("return") || document.referrer || "",
      };
      out = JSON.stringify(ctx);
    } catch (e) {
      out = "";
    }
    var bufferSize = lengthBytesUTF8(out) + 1;
    var buffer = _malloc(bufferSize);
    stringToUTF8(out, buffer, bufferSize);
    return buffer;
  },

  AdilishaBridge_PostMessage: function (namePtr, payloadPtr) {
    try {
      var name = UTF8ToString(namePtr);
      var payload = UTF8ToString(payloadPtr);
      var parsed = {};
      try { parsed = JSON.parse(payload); } catch (e) { parsed = { raw: payload }; }
      var msg = { source: "adilisha-lab", type: name, payload: parsed };
      if (window.parent && window.parent !== window) {
        window.parent.postMessage(msg, "*");
      } else {
        window.postMessage(msg, "*");
      }
    } catch (e) {
      console.error("[AdilishaBridge] postMessage failed", e);
    }
  },

  AdilishaBridge_OpenExperiment: function (slugPtr) {
    var slug = UTF8ToString(slugPtr);
    try {
      var msg = { source: "adilisha-lab", type: "open-experiment", payload: { slug: slug } };
      if (window.parent && window.parent !== window) {
        window.parent.postMessage(msg, "*");
      } else {
        // Not embedded: fall back to sibling folder on the same host.
        window.location.href = "../" + slug + "/";
      }
    } catch (e) {
      console.error("[AdilishaBridge] OpenExperiment failed", e);
    }
  },

  AdilishaBridge_ReturnToLab: function () {
    try {
      var msg = { source: "adilisha-lab", type: "return-to-lab", payload: {} };
      if (window.parent && window.parent !== window) {
        window.parent.postMessage(msg, "*");
      } else {
        window.location.href = "../lab/";
      }
    } catch (e) {
      console.error("[AdilishaBridge] ReturnToLab failed", e);
    }
  },
});
