let modalLockCount = 0;

function isScrollable(element) {
    if (!(element instanceof HTMLElement)) {
        return false;
    }

    const { overflowY } = getComputedStyle(element);
    return /(auto|scroll|overlay)/.test(overflowY) && element.scrollHeight > element.clientHeight + 1;
}

function findScrollableAncestor(startElement, boundaryElement) {
    let current = startElement instanceof HTMLElement ? startElement : boundaryElement;

    while (current instanceof HTMLElement) {
        if (isScrollable(current)) {
            return current;
        }

        if (current === boundaryElement) {
            break;
        }

        current = current.parentElement;
    }

    return isScrollable(boundaryElement) ? boundaryElement : null;
}

function canConsumeScroll(element, deltaY) {
    if (!(element instanceof HTMLElement) || deltaY === 0) {
        return false;
    }

    if (deltaY < 0) {
        return element.scrollTop > 0;
    }

    return element.scrollTop + element.clientHeight < element.scrollHeight;
}

function getFocusableElements(root) {
    if (!root) {
        return [];
    }

    const selector = [
        'a[href]',
        'button:not([disabled])',
        'input:not([disabled])',
        'select:not([disabled])',
        'textarea:not([disabled])',
        '[tabindex]:not([tabindex="-1"])'
    ].join(',');

    return Array.from(root.querySelectorAll(selector))
        .filter((element) => !element.hasAttribute('hidden') && element.getAttribute('aria-hidden') !== 'true');
}

function resolveInitialFocus(dialog, closeButton, initialFocusSelector) {
    if (dialog && initialFocusSelector) {
        const matchingElement = dialog.querySelector(initialFocusSelector);
        if (matchingElement instanceof HTMLElement) {
            return matchingElement;
        }
    }

    if (closeButton instanceof HTMLElement) {
        return closeButton;
    }

    const firstFocusableElement = getFocusableElements(dialog)[0];
    if (firstFocusableElement instanceof HTMLElement) {
        return firstFocusableElement;
    }

    return dialog;
}

function lockBodyScroll() {
    modalLockCount += 1;
    if (modalLockCount === 1) {
        document.body.classList.add('modal-scroll-lock');
    }
}

function unlockBodyScroll() {
    modalLockCount = Math.max(0, modalLockCount - 1);
    if (modalLockCount === 0) {
        document.body.classList.remove('modal-scroll-lock');
    }
}

export function activate(overlay, dialog, closeButton, initialFocusSelector, dotNetRef) {
    if (!overlay || !dialog) {
        return;
    }

    deactivate(overlay);

    const previousActiveElement = document.activeElement;
    const handler = (event) => {
        if (event.key === 'Escape') {
            event.preventDefault();
            dotNetRef.invokeMethodAsync('RequestCloseAsync');
            return;
        }

        if (event.key !== 'Tab') {
            return;
        }

        const focusableElements = getFocusableElements(dialog);
        if (focusableElements.length === 0) {
            event.preventDefault();
            dialog.focus();
            return;
        }

        const firstElement = focusableElements[0];
        const lastElement = focusableElements[focusableElements.length - 1];
        const activeElement = document.activeElement;

        if (event.shiftKey && activeElement === firstElement) {
            event.preventDefault();
            lastElement.focus();
            return;
        }

        if (!event.shiftKey && activeElement === lastElement) {
            event.preventDefault();
            firstElement.focus();
        }
    };

    const wheelHandler = (event) => {
        const scrollContainer = findScrollableAncestor(event.target, dialog);
        if (!scrollContainer || !canConsumeScroll(scrollContainer, event.deltaY)) {
            return;
        }

        scrollContainer.scrollTop += event.deltaY;
        event.preventDefault();
    };

    overlay.__esixModalKeydownHandler = handler;
    overlay.__esixModalWheelHandler = wheelHandler;
    overlay.__esixModalPreviousActive = previousActiveElement instanceof HTMLElement ? previousActiveElement : null;
    overlay.__esixModalDotNetRef = dotNetRef;
    overlay.__esixModalScrollLocked = true;

    document.addEventListener('keydown', handler);
    dialog.addEventListener('wheel', wheelHandler, { passive: false });
    lockBodyScroll();

    const focusTarget = resolveInitialFocus(dialog, closeButton, initialFocusSelector);
    queueMicrotask(() => {
        focusTarget.focus();
    });
}

export function deactivate(overlay) {
    if (!overlay) {
        return;
    }

    if (overlay.__esixModalKeydownHandler) {
        document.removeEventListener('keydown', overlay.__esixModalKeydownHandler);
        delete overlay.__esixModalKeydownHandler;
    }

    if (overlay.__esixModalWheelHandler && overlay.firstElementChild instanceof HTMLElement) {
        overlay.firstElementChild.removeEventListener('wheel', overlay.__esixModalWheelHandler);
        delete overlay.__esixModalWheelHandler;
    }

    if (overlay.__esixModalDotNetRef) {
        overlay.__esixModalDotNetRef.dispose();
        delete overlay.__esixModalDotNetRef;
    }

    if (overlay.__esixModalScrollLocked) {
        unlockBodyScroll();
        delete overlay.__esixModalScrollLocked;
    }

    if (overlay.__esixModalPreviousActive instanceof HTMLElement) {
        overlay.__esixModalPreviousActive.focus();
    }

    delete overlay.__esixModalPreviousActive;
}