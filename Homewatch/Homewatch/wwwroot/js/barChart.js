(() => {
    "use strict";

    const GROW_DURATION = 350;
    const FONT_SIZE = 11;
    const LINE_HEIGHT = 14;
    const TEXT_GAP = 4;
    const CAPTION_DISTANCE = 5;
    const CAPTION_OUTLINE_WIDTH = 4;
    const UNIT_SPACE = 28;
    const LEFT_SPACE = 4;
    const RIGHT_SPACE = 8;
    const AXIS_LABEL_MARGIN = 8;
    const MAXIMUM_BAR_WIDTH = 96;

    const instances = new Map();
    const textContext = document.createElement("canvas").getContext("2d");

    function measureText(text, fontFamily) {
        textContext.font = `${FONT_SIZE}px ${fontFamily}`;

        return textContext.measureText(text).width;
    }

    function splitInTwoLines(text, measure) {
        const words = text.split(" ");
        let bestLines = [text];
        let bestWidth = Infinity;

        for (let index = 1; index < words.length; index++) {
            const lines = [words.slice(0, index).join(" "), words.slice(index).join(" ")];
            const width = Math.max(...lines.map(measure));

            if (width < bestWidth) {
                bestLines = lines;
                bestWidth = width;
            }
        }

        return bestLines;
    }

    function createTextLayout(texts, barSpace, measure) {
        const longestText = Math.max(0, ...texts.map(measure));

        if (longestText + TEXT_GAP <= barSpace) {
            return { format: (text) => text, rotate: 0, height: LINE_HEIGHT, step: 1 };
        }

        const wrap = (text) => splitInTwoLines(text, measure);
        const longestLine = Math.max(...texts.flatMap(wrap).map(measure));

        if (longestLine + TEXT_GAP <= barSpace) {
            return { format: (text) => wrap(text).join("\n"), rotate: 0, height: LINE_HEIGHT * 2, step: 1 };
        }

        return { format: (text) => text, rotate: 90, height: longestText, step: Math.ceil(LINE_HEIGHT / barSpace) };
    }

    function isShown(index, layout, bars) {
        return (bars.length - 1 - index) % layout.step === 0;
    }

    function formatValue({ options, numberFormat }, value) {
        return `${numberFormat.format(value)} ${options.unit}`;
    }

    function createCaptions(instance) {
        return instance.bars.map(({ value }) => value === 0 ? "" : formatValue(instance, value));
    }

    function getBarSpace({ chart, bars }, measure) {
        const highestValue = Math.max(...bars.map((bar) => bar.value));
        const axisLabelSpace = measure(Math.ceil(highestValue).toLocaleString("en-US")) + AXIS_LABEL_MARGIN;
        const plotWidth = chart.getWidth() - LEFT_SPACE - RIGHT_SPACE - axisLabelSpace;

        return Math.max(1, plotWidth / bars.length);
    }

    function createCaptionLabel(layout, captions, readColor) {
        const alignment = layout.rotate === 0 ? {} : { align: "left", verticalAlign: "middle" };

        return {
            ...alignment,
            show: true,
            position: "top",
            distance: CAPTION_DISTANCE,
            rotate: layout.rotate,
            color: readColor("text-primary"),
            textBorderColor: readColor("surface"),
            textBorderWidth: CAPTION_OUTLINE_WIDTH,
            fontSize: FONT_SIZE,
            lineHeight: LINE_HEIGHT,
            formatter: ({ dataIndex }) => isShown(dataIndex, layout, captions) ? layout.format(captions[dataIndex]) : ""
        };
    }

    function createTooltip(instance, { label, value, detail }) {
        const content = document.createElement("div");
        const texts = [
            ["div", label],
            ["strong", formatValue(instance, value)],
            ["div", detail]
        ];

        for (const [tagName, text] of texts.filter(([, text]) => text !== "")) {
            const element = document.createElement(tagName);

            element.textContent = text;
            content.append(element);
        }

        return content;
    }

    function createOption(instance, isAnimated) {
        const { element, bars, options } = instance;
        const style = getComputedStyle(element);
        const readColor = (name) => style.getPropertyValue(`--mud-palette-${name}`).trim();
        const measure = (text) => measureText(text, style.fontFamily);
        const barSpace = getBarSpace(instance, measure);
        const dateLayout = createTextLayout(bars.map((bar) => bar.label), barSpace, measure);
        const captions = createCaptions(instance);
        const captionLayout = createTextLayout(captions, barSpace, measure);
        const captionSpace = captionLayout.height + CAPTION_DISTANCE * 2;
        const textStyle = { color: readColor("text-secondary"), fontSize: FONT_SIZE };

        return {
            animation: isAnimated && !window.matchMedia("(prefers-reduced-motion: reduce)").matches,
            animationDuration: GROW_DURATION,
            animationEasing: "cubicOut",
            textStyle: { fontFamily: style.fontFamily },
            grid: {
                left: LEFT_SPACE,
                right: RIGHT_SPACE,
                top: Math.max(UNIT_SPACE, captionSpace),
                bottom: 4,
                outerBoundsMode: "same",
                outerBoundsContain: "axisLabel"
            },
            tooltip: {
                trigger: "axis",
                confine: true,
                backgroundColor: readColor("surface"),
                borderColor: readColor("primary"),
                borderWidth: 1,
                textStyle: { color: readColor("text-primary"), fontSize: 12 },
                axisPointer: { type: "shadow", shadowStyle: { color: readColor("primary"), opacity: 0.12 } },
                formatter: (items) => createTooltip(instance, bars[items[0].dataIndex])
            },
            xAxis: {
                type: "category",
                data: bars.map((bar) => bar.label),
                axisLine: { lineStyle: { color: readColor("lines-default") } },
                axisTick: { show: false },
                axisLabel: {
                    ...textStyle,
                    interval: (index) => isShown(index, dateLayout, bars),
                    rotate: dateLayout.rotate,
                    lineHeight: LINE_HEIGHT,
                    formatter: dateLayout.format
                }
            },
            yAxis: {
                type: "value",
                name: options.unit,
                nameGap: 14,
                nameTextStyle: { ...textStyle, align: "right", padding: [0, AXIS_LABEL_MARGIN, 0, 0] },
                splitNumber: 5,
                splitLine: { lineStyle: { color: readColor("lines-default"), width: 1 } },
                axisLabel: { ...textStyle, margin: AXIS_LABEL_MARGIN }
            },
            series: [{
                type: "bar",
                data: bars.map((bar) => bar.value),
                barCategoryGap: "25%",
                barMaxWidth: MAXIMUM_BAR_WIDTH,
                itemStyle: { color: readColor("primary"), borderRadius: [4, 4, 0, 0] },
                emphasis: { disabled: true },
                label: createCaptionLabel(captionLayout, captions, readColor)
            }]
        };
    }

    function fitToElement({ element, chart }) {
        if (element.clientWidth === chart.getWidth() && element.clientHeight === chart.getHeight()) {
            return false;
        }

        chart.resize();

        return true;
    }

    function create(element) {
        const instance = { element, chart: window.echarts.init(element) };

        instance.resizeObserver = new ResizeObserver(() => {
            if (fitToElement(instance)) {
                instance.chart.setOption(createOption(instance, false), true);
            }
        });

        instances.set(element, instance);

        return instance;
    }

    function render(element, options, bars) {
        if (!element.isConnected) {
            return;
        }

        const instance = instances.get(element) ?? create(element);

        instance.options = options;
        instance.bars = bars;
        instance.numberFormat = new Intl.NumberFormat(undefined, { maximumFractionDigits: options.decimalPlaces });

        fitToElement(instance);
        instance.chart.clear();
        instance.chart.setOption(createOption(instance, true), true);
        instance.resizeObserver.observe(element);
    }

    function dispose(element) {
        const instance = instances.get(element);

        if (!instance) {
            return;
        }

        instance.resizeObserver.disconnect();
        instance.chart.dispose();
        instances.delete(element);
    }

    window.barChart = { render, dispose };
})();
