window.previewVideo = (() => {
    "use strict";

    const CARD_SELECTOR = "[data-hover-video]";
    const SECTION_SELECTOR = "[data-active-video]";
    const PANEL_SELECTOR = "[data-active-video-panel]";
    const FINISHING_SPEED = 2;
    const SUPPORTS_TRANSPARENT_VIDEO = !navigator.vendor.includes("Apple");

    let isUpdateScheduled = false;

    if (!SUPPORTS_TRANSPARENT_VIDEO) {
        document.documentElement.classList.add("no-transparent-video");
    }

    function findVideo(event) {
        const card = event.target.closest(CARD_SELECTOR);
        const movedInsideCard = card?.contains(event.relatedTarget);

        return card && !movedInsideCard ? card.querySelector("video") : null;
    }

    function repeat(video) {
        if (!SUPPORTS_TRANSPARENT_VIDEO) {
            return;
        }

        video.muted = true;
        video.loop = true;
        video.playbackRate = 1;
        video.play().catch(() => { });
    }

    function finish(video) {
        video.loop = false;
        video.playbackRate = FINISHING_SPEED;
    }

    function findActiveSection(sections) {
        const page = document.documentElement;

        if (page.scrollTop > 0 && page.scrollTop + page.clientHeight >= page.scrollHeight - 1) {
            return sections.at(-1);
        }

        return sections.find((section) => {
            const panel = section.querySelector(PANEL_SELECTOR);
            const stickyTop = parseFloat(getComputedStyle(panel).top) || 0;

            return section.getBoundingClientRect().bottom > stickyTop + panel.offsetHeight / 2;
        });
    }

    function playActiveSection() {
        isUpdateScheduled = false;

        const sections = [...document.querySelectorAll(SECTION_SELECTOR)];
        const activeSection = findActiveSection(sections);

        for (const section of sections) {
            const video = section.querySelector("video");

            if (!video) {
                continue;
            }

            const isRepeating = video.loop && !video.paused;

            if (section === activeSection && !isRepeating) {
                repeat(video);
            } else if (section !== activeSection && video.loop) {
                finish(video);
            }
        }
    }

    function scheduleUpdate() {
        if (!isUpdateScheduled) {
            isUpdateScheduled = true;
            requestAnimationFrame(playActiveSection);
        }
    }

    document.addEventListener("pointerover", (event) => {
        const video = findVideo(event);

        if (video && event.pointerType !== "touch") {
            repeat(video);
        }
    });

    document.addEventListener("pointerout", (event) => {
        const video = findVideo(event);

        if (video) {
            finish(video);
        }
    });

    document.addEventListener("scroll", scheduleUpdate, { capture: true, passive: true });
    window.addEventListener("resize", scheduleUpdate);

    return { playActiveSection: scheduleUpdate, repeat };
})();
