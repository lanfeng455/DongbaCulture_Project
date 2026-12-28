mergeInto(LibraryManager.library, {
  ForestReadTouch: function (layout, chinese) {
    var read = Module['canvas']['forestReadTouch'];
    return read ? read(layout, chinese) : 0;
  },
  ForestSetRenderWidth: function (width) {
    var canvas = Module['canvas'];
    if (canvas && canvas['forestSetRenderWidth']) canvas['forestSetRenderWidth'](width);
  },

  // IDBFS flushes asynchronously. Keep at most one write in flight, then
  // flush again if either slot changed while the previous snapshot was saving.
  ForestFlushSaves__deps: ['$FS'],
  ForestFlushSaves: function () {
    var state = Module['forestSaveSync'] || (Module['forestSaveSync'] = {});
    if (state.busy) {
      state.dirty = true;
      return;
    }
    function flush() {
      state.busy = true;
      state.dirty = false;
      function done(err) {
        state.busy = false;
        if (err) console.warn('[ForestSave] Browser storage sync failed', err);
        if (state.dirty) flush();
      }
      try { FS.syncfs(false, done); }
      catch (err) { done(err); }
    }
    flush();
  },

  ForestDownloadPng: function (name, bytes, length) {
    try {
      // Blob takes its own copy before Unity releases or reuses the byte array.
      var png = new Blob([HEAPU8.subarray(bytes, bytes + length)], {type: 'image/png'});
      var url = URL.createObjectURL(png);
      var link = document.createElement('a');
      link.download = UTF8ToString(name);
      link.href = url;
      link.style.display = 'none';
      document.body.appendChild(link);
      try { link.click(); }
      finally {
        link.remove();
        setTimeout(function () { URL.revokeObjectURL(url); }, 30000);
      }
      return 1;
    } catch (err) {
      console.warn('[SandboxPhoto] Could not request download', err);
      return 0;
    }
  }
});
