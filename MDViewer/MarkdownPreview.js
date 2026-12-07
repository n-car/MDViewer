(function () {
    const preview = document.currentScript;

    function openLocalLink(event) {
        const linkId = event.target.closest('a[data-mdviewer-link]')?.dataset.mdviewerLink;
        if (!linkId?.startsWith(preview.nonce + '/')) {
            return;
        }

        event.preventDefault();
        window.chrome.webview.postMessage(linkId);
    }

    document.addEventListener('click', openLocalLink);
    document.addEventListener('auxclick', event => {
        if (event.button === 1) {
            openLocalLink(event);
        }
    });
    window.addEventListener('pageshow', event => {
        if (event.persisted) {
            window.chrome.webview.postMessage(preview.nonce);
        }
    });

    function showError(block, error) {
        console.warn('Mermaid:', error);
        const message = document.createElement('p');
        message.className = 'mermaid-error';
        message.textContent = preview.dataset.error;
        block.before(message);
    }

    function initializeMermaid(mermaid, theme) {
        mermaid.initialize({
            startOnLoad: false,
            securityLevel: 'strict',
            suppressErrorRendering: true,
            theme
        });
    }

    document.addEventListener('DOMContentLoaded', async () => {
        const blocks = document.querySelectorAll(
            'pre.mermaid, pre:has(> code[class~="language-mermaid" i]), pre[lang="mermaid" i], .highlight-source-mermaid > pre'
        );

        try {
            if (blocks.length === 0) {
                return;
            }

            await new Promise((resolve, reject) => {
                const library = document.createElement('script');
                library.nonce = preview.nonce;
                library.src = preview.dataset.library;
                library.onload = resolve;
                library.onerror = reject;
                document.head.append(library);
            });

            const theme = preview.dataset.theme;
            const mermaid = window.mermaid;
            initializeMermaid(mermaid, theme);

            const svgTemplate = document.createElement('template');
            const svgSerializer = new XMLSerializer();
            async function renderDiagramImage(id, source) {
                const { svg } = await mermaid.render(id, source);
                // Mermaid can emit HTML line breaks in SVG labels. Reserialize them as XML for the image.
                svgTemplate.innerHTML = svg;
                const svgRoot = svgTemplate.content.querySelector('svg');
                const image = new Image();
                image.alt = svgRoot.querySelector(':scope > title')?.textContent || preview.dataset.label;
                const width = svgRoot.viewBox?.baseVal.width;
                if (width > 0) {
                    image.width = Math.ceil(width);
                }
                image.src = 'data:image/svg+xml;charset=utf-8,' +
                    encodeURIComponent(svgSerializer.serializeToString(svgRoot));
                await image.decode();
                return image;
            }

            const darkDiagrams = [];
            for (const [index, block] of blocks.entries()) {
                try {
                    const id = 'mermaid-' + preview.nonce + '-' + index;
                    const source = block.textContent;
                    const image = await renderDiagramImage(id, source);
                    const diagram = document.createElement('figure');
                    diagram.className = theme === 'dark' ? 'mermaid-diagram mermaid-dark' : 'mermaid-diagram';
                    diagram.append(image);
                    block.replaceWith(diagram);
                    if (theme === 'dark') {
                        darkDiagrams.push({ id, source, diagram });
                    }
                } catch (error) {
                    showError(block, error);
                }
            }

            if (darkDiagrams.length > 0) {
                let printPreparation;
                window.mdviewerPreparePrint = () => printPreparation ??= prepareLightDiagrams();
            }

            async function prepareLightDiagrams() {
                initializeMermaid(mermaid, 'default');
                for (const { id, source, diagram } of darkDiagrams) {
                    try {
                        const image = await renderDiagramImage(id + '-print', source);
                        image.className = 'mermaid-print';
                        diagram.append(image);
                    } catch (error) {
                        console.warn('Mermaid print:', error);
                    }
                }
            }
        } catch (error) {
            blocks.forEach(block => showError(block, error));
        } finally {
            window.chrome.webview.postMessage(preview.nonce);
        }
    }, { once: true });
})();
