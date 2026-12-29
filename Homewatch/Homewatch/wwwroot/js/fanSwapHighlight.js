(() => {
  const roomFanSelector = ".fan-room > .mud-drop-item";
  const targetAttribute = "data-swap-target";

  let draggedFan = null;
  let targetFan = null;

  const findFan = (node) => {
    const element = node instanceof Element ? node : node.parentElement;

    return element?.closest(roomFanSelector) ?? null;
  };

  const highlight = (fan) => {
    if (fan === targetFan) {
      return;
    }

    targetFan?.removeAttribute(targetAttribute);
    fan?.setAttribute(targetAttribute, "");
    targetFan = fan;
  };

  const highlightSwapTarget = (event) => {
    if (!draggedFan) {
      return;
    }

    const fan = findFan(event.target);
    const canSwap = fan && fan !== draggedFan && fan.parentElement === draggedFan.parentElement;

    highlight(canSwap ? fan : null);
  };

  const endDrag = () => {
    draggedFan = null;
    highlight(null);
  };

  document.addEventListener("dragstart", (event) => (draggedFan = findFan(event.target)));
  document.addEventListener("dragover", highlightSwapTarget);
  document.addEventListener("drop", endDrag, true);
  document.addEventListener("dragend", endDrag, true);
})();
