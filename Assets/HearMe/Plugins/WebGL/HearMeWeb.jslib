// Funciones del navegador para la versión web de HearMe:
// - Micrófono: getUserMedia + Web Audio. El audio se convierte a 16 kHz mono y queda en memoria
//   (en esta pestaña) hasta que Unity lo lee. No se envía a ningún lado desde aquí.
// - Configuración: dirección del servidor de IA definida en index.html (window.HEARME_API_URL).
// - Descargas: entrega un archivo (por ejemplo, el guion en Word) como descarga del navegador.
var HearMeWebPlugin = {
  $HearMeMic: {
    state: 0,        // 0 apagado, 1 pidiendo permiso, 2 grabando, 3 permiso denegado, 4 sin micrófono, 5 otro error
    stream: null,
    ctx: null,
    source: null,
    node: null,
    queue: [],       // Float32Array a 16 kHz pendientes de leer
    queued: 0,
    carry: 0,        // posición fraccionaria para la conversión de frecuencia
    targetRate: 16000,

    stop: function () {
      try { if (HearMeMic.node) { HearMeMic.node.onaudioprocess = null; HearMeMic.node.disconnect(); } } catch (e) {}
      try { if (HearMeMic.source) HearMeMic.source.disconnect(); } catch (e) {}
      try { if (HearMeMic.stream) HearMeMic.stream.getTracks().forEach(function (t) { t.stop(); }); } catch (e) {}
      try { if (HearMeMic.ctx) HearMeMic.ctx.close(); } catch (e) {}
      HearMeMic.node = HearMeMic.source = HearMeMic.stream = HearMeMic.ctx = null;
    },

    push: function (input, inRate) {
      var ratio = inRate / HearMeMic.targetRate;
      var outLength = Math.floor((input.length - HearMeMic.carry) / ratio);
      if (outLength <= 0) return;
      var out = new Float32Array(outLength);
      var pos = HearMeMic.carry;
      for (var i = 0; i < outLength; i++) {
        // pos puede empezar un poco antes de 0 (resto del bloque anterior): se recorta para no leer fuera del bloque.
        var start = Math.max(0, Math.floor(pos));
        var end = Math.max(start + 1, Math.min(input.length, Math.floor(pos + ratio)));
        var sum = 0, n = 0;
        for (var j = start; j < end && j < input.length; j++) { sum += input[j]; n++; }
        var value = n > 0 ? sum / n : 0;
        out[i] = isFinite(value) ? value : 0;
        pos += ratio;
      }
      HearMeMic.carry = pos - input.length;
      HearMeMic.queue.push(out);
      HearMeMic.queued += out.length;
      // Límite de seguridad: si Unity no lee (pestaña en segundo plano), se guardan como máximo 60 s pendientes.
      while (HearMeMic.queued > HearMeMic.targetRate * 60 && HearMeMic.queue.length > 1) {
        HearMeMic.queued -= HearMeMic.queue.shift().length;
      }
    }
  },

  HearMeMic_IsSupported: function () {
    var AC = window.AudioContext || window.webkitAudioContext;
    return (navigator.mediaDevices && navigator.mediaDevices.getUserMedia && AC && window.isSecureContext) ? 1 : 0;
  },

  HearMeMic_Start: function () {
    HearMeMic.stop();
    HearMeMic.queue = []; HearMeMic.queued = 0; HearMeMic.carry = 0;
    HearMeMic.state = 1;
    navigator.mediaDevices.getUserMedia({ audio: { channelCount: 1, echoCancellation: false, noiseSuppression: false, autoGainControl: true } })
      .then(function (stream) {
        if (HearMeMic.state !== 1) { stream.getTracks().forEach(function (t) { t.stop(); }); return; }
        var AC = window.AudioContext || window.webkitAudioContext;
        var ctx = new AC();
        var source = ctx.createMediaStreamSource(stream);
        var node = ctx.createScriptProcessor(4096, 1, 1);
        var mute = ctx.createGain(); mute.gain.value = 0;
        node.onaudioprocess = function (ev) { HearMeMic.push(ev.inputBuffer.getChannelData(0), ctx.sampleRate); };
        source.connect(node); node.connect(mute); mute.connect(ctx.destination);
        if (ctx.state === 'suspended') ctx.resume();
        stream.getAudioTracks().forEach(function (t) { t.onended = function () { if (HearMeMic.state === 2) { HearMeMic.state = 5; } }; });
        HearMeMic.stream = stream; HearMeMic.ctx = ctx; HearMeMic.source = source; HearMeMic.node = node;
        HearMeMic.state = 2;
      })
      .catch(function (err) {
        var name = err && err.name;
        HearMeMic.state = (name === 'NotAllowedError' || name === 'SecurityError') ? 3 : (name === 'NotFoundError' || name === 'OverconstrainedError') ? 4 : 5;
        console.warn('[HearMe] Micrófono no disponible: ' + name);
      });
  },

  HearMeMic_Stop: function () {
    HearMeMic.stop();
    HearMeMic.state = 0;
  },

  HearMeMic_State: function () {
    return HearMeMic.state;
  },

  HearMeMic_Available: function () {
    return HearMeMic.queued;
  },

  // Copia hasta maxCount muestras al arreglo de Unity (float[]) y devuelve cuántas copió.
  // Las direcciones se leen sin signo (>>> 0): con más de 2 GB de memoria llegarían como números negativos.
  HearMeMic_Read: function (bufferPtr, maxCount) {
    var copied = 0;
    var base = (bufferPtr >>> 0) / 4;
    while (copied < maxCount && HearMeMic.queue.length > 0) {
      var chunk = HearMeMic.queue[0];
      var take = Math.min(chunk.length, maxCount - copied);
      HEAPF32.set(chunk.subarray(0, take), base + copied);
      copied += take;
      if (take === chunk.length) { HearMeMic.queue.shift(); } else { HearMeMic.queue[0] = chunk.subarray(take); }
    }
    HearMeMic.queued -= copied;
    return copied;
  },

  HearMeWeb_ApiUrl: function () {
    var url = (typeof window.HEARME_API_URL === 'string') ? window.HEARME_API_URL : '';
    var size = lengthBytesUTF8(url) + 1;
    var ptr = _malloc(size);
    stringToUTF8(url, ptr >>> 0, size);
    return ptr;
  },

  // Guarda en el almacenamiento del navegador (IndexedDB) los archivos escritos en persistentDataPath (historial).
  HearMeWeb_SyncFiles: function () {
    try {
      FS.syncfs(false, function (err) { if (err) console.warn('[HearMe] No se pudo guardar el historial en el navegador: ' + err); });
    } catch (e) {
      console.warn('[HearMe] No se pudo guardar el historial en el navegador: ' + e);
    }
  },

  HearMeWeb_Download: function (namePtr, bytesPtr, length, mimePtr) {
    var name = UTF8ToString(namePtr >>> 0), mime = UTF8ToString(mimePtr >>> 0);
    var start = bytesPtr >>> 0;
    var bytes = HEAPU8.slice(start, start + length);
    var url = URL.createObjectURL(new Blob([bytes], { type: mime }));
    var a = document.createElement('a');
    a.href = url; a.download = name; a.style.display = 'none';
    document.body.appendChild(a); a.click();
    setTimeout(function () { document.body.removeChild(a); URL.revokeObjectURL(url); }, 1000);
  }
};

autoAddDeps(HearMeWebPlugin, '$HearMeMic');
mergeInto(LibraryManager.library, HearMeWebPlugin);
