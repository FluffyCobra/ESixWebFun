export function initialize(host, dotNetRef) {
    if (!host || host.__esixWordCloudHandler) {
        return;
    }

    decorateInteractiveTags(host);

    const handler = (event) => {
        if (!(event.target instanceof Element)) {
            return;
        }

        const textElement = event.target.closest('text[data-tag]');
        if (!textElement) {
            return;
        }

        const tag = textElement.getAttribute('data-tag');
        if (!tag) {
            return;
        }

        highlightTag(host, tag);
        dotNetRef.invokeMethodAsync('NotifyTagSelected', tag);
    };

    const keydownHandler = (event) => {
        if (!(event.target instanceof Element)) {
            return;
        }

        if (event.key !== 'Enter' && event.key !== ' ') {
            return;
        }

        const textElement = event.target.closest('text[data-tag]');
        if (!textElement) {
            return;
        }

        event.preventDefault();

        const tag = textElement.getAttribute('data-tag');
        if (!tag) {
            return;
        }

        highlightTag(host, tag);
        dotNetRef.invokeMethodAsync('NotifyTagSelected', tag);
    };

    host.addEventListener('click', handler);
    host.addEventListener('keydown', keydownHandler);
    host.__esixWordCloudHandler = handler;
    host.__esixWordCloudKeydownHandler = keydownHandler;
}

export function highlightTag(host, tag) {
    clearSelection(host);

    if (!host || !tag) {
        return;
    }

    const textElements = host.querySelectorAll('text[data-tag]');
    for (const textElement of textElements) {
        if (textElement.getAttribute('data-tag') === tag) {
            textElement.classList.add('is-selected-tag');
            textElement.setAttribute('aria-pressed', 'true');
        }
    }
}

export function clearSelection(host) {
    if (!host) {
        return;
    }

    const selected = host.querySelectorAll('text.is-selected-tag');
    for (const textElement of selected) {
        textElement.classList.remove('is-selected-tag');
        textElement.setAttribute('aria-pressed', 'false');
    }
}

function decorateInteractiveTags(host) {
    const textElements = host.querySelectorAll('text[data-tag]');
    for (const textElement of textElements) {
        const tag = textElement.getAttribute('data-tag');
        if (!tag) {
            continue;
        }

        textElement.setAttribute('tabindex', '0');
        textElement.setAttribute('role', 'button');
        textElement.setAttribute('aria-pressed', 'false');
        textElement.setAttribute('aria-label', `Tag ${tag}. Press Enter or Space to open related posts.`);
    }
}

export function dispose(host) {
    if (!host || !host.__esixWordCloudHandler) {
        return;
    }

    host.removeEventListener('click', host.__esixWordCloudHandler);
    if (host.__esixWordCloudKeydownHandler) {
        host.removeEventListener('keydown', host.__esixWordCloudKeydownHandler);
        delete host.__esixWordCloudKeydownHandler;
    }
    delete host.__esixWordCloudHandler;
}