export function enableImmediateDrag(card, onDrop) {
  let drag = null;

  // Allow touch dragging without scrolling the page or selecting text.
  card.style.touchAction = "none";
  card.style.userSelect = "none";

  function resetDrag() {
    drag = null;
    card.style.transform = "";
  }

  card.onpointerdown = event => {
    if (drag || !event.isPrimary || event.button !== 0) return;

    // Ignore presses on the empty wrapper while an answer is being processed.
    if (!event.target.closest("[data-drag-item]")) return;

    event.preventDefault();
    drag = { id: event.pointerId, x: event.clientX, y: event.clientY };
    card.setPointerCapture(event.pointerId);
  };

  card.onpointermove = event => {
    if (drag?.id !== event.pointerId) return;

    const x = event.clientX - drag.x;
    const y = event.clientY - drag.y;
    card.style.transform = `translate(${x}px, ${y}px)`;
  };

  card.onpointerup = async event => {
    if (drag?.id !== event.pointerId) return;

    // Look underneath the dragged item for the bin at the release position.
    const bin = document.elementsFromPoint(event.clientX, event.clientY)
      .find(element => element.hasAttribute("data-bin"));

    const droppedItem = card.querySelector("[data-drag-item]");
    if (!bin || !droppedItem) {
      resetDrag();
      return;
    }

    // Hide this item at the bin before moving the wrapper back to the center.
    droppedItem.style.visibility = "hidden";
    resetDrag();

    let accepted = false;
    try {
      accepted = await onDrop.invokeMethodAsync("HandleBinDrop", bin.dataset.bin);
    } finally {
      // Restore the item for another attempt if the answer was not registered.
      if (!accepted) {
        droppedItem.style.visibility = "";
      }
    }
  };

  // Reset the drag if the browser releases pointer capture unexpectedly.
  card.onlostpointercapture = resetDrag;
}
