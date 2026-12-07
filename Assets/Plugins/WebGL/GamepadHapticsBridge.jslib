mergeInto(LibraryManager.library, {
  GamepadHaptics_IsSupported: function () {
    try {
      if (typeof navigator === "undefined" || typeof navigator.getGamepads !== "function") return 0;
      var pads = navigator.getGamepads();
      if (!pads) return 0;
      for (var i = 0; i < pads.length; i++) {
        var gp = pads[i];
        if (!gp || !gp.connected) continue;
        if (gp.vibrationActuator && typeof gp.vibrationActuator.playEffect === "function") return 1;
        if (gp.hapticActuators && gp.hapticActuators.length > 0 && typeof gp.hapticActuators[0].pulse === "function") return 1;
      }
    } catch (e) {}
    return 0;
  },

  GamepadHaptics_Apply: function (strongMagnitude, weakMagnitude, durationMs) {
    try {
      if (typeof navigator === "undefined" || typeof navigator.getGamepads !== "function") return;
      var pads = navigator.getGamepads();
      if (!pads) return;
      var strong = Math.max(0, Math.min(1, strongMagnitude));
      var weak = Math.max(0, Math.min(1, weakMagnitude));
      var dur = Math.max(40, Math.min(1000, durationMs | 0));
      for (var i = 0; i < pads.length; i++) {
        var gp = pads[i];
        if (!gp || !gp.connected) continue;
        if (gp.vibrationActuator && typeof gp.vibrationActuator.playEffect === "function") {
          var p = gp.vibrationActuator.playEffect("dual-rumble", {
            startDelay: 0,
            duration: dur,
            strongMagnitude: strong,
            weakMagnitude: weak
          });
          if (p && typeof p.catch === "function") p.catch(function () {});
        } else if (gp.hapticActuators && gp.hapticActuators.length > 0 && typeof gp.hapticActuators[0].pulse === "function") {
          var avg = Math.max(strong, weak);
          var p2 = gp.hapticActuators[0].pulse(avg, dur);
          if (p2 && typeof p2.catch === "function") p2.catch(function () {});
        }
      }
    } catch (e) {}
  },

  GamepadHaptics_Stop: function () {
    try {
      if (typeof navigator === "undefined" || typeof navigator.getGamepads !== "function") return;
      var pads = navigator.getGamepads();
      if (!pads) return;
      for (var i = 0; i < pads.length; i++) {
        var gp = pads[i];
        if (!gp || !gp.connected) continue;
        if (gp.vibrationActuator && typeof gp.vibrationActuator.reset === "function") {
          var p = gp.vibrationActuator.reset();
          if (p && typeof p.catch === "function") p.catch(function () {});
        } else if (gp.vibrationActuator && typeof gp.vibrationActuator.playEffect === "function") {
          var p2 = gp.vibrationActuator.playEffect("dual-rumble", {
            startDelay: 0,
            duration: 1,
            strongMagnitude: 0,
            weakMagnitude: 0
          });
          if (p2 && typeof p2.catch === "function") p2.catch(function () {});
        }
      }
    } catch (e) {}
  }
});
