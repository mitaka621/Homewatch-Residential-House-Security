(() => {
    "use strict";

    const LINE_SMOOTHNESS = 0.5;
    const REVEAL_DURATION = 350;
    const HISTORY_BAR_SPACE = 40;
    const LEGEND_SPACE = 30;
    const UNIT_SPACE = 28;
    const MARKER_SPACE = 38;
    const MARKER_HALF_WIDTH = 24;
    const MARKER_OVERHANG = 10;
    const LIMITED_AXIS_PARTS = 4;
    const DAY_DURATION = 86400000;
    const MINIMUM_ZOOMED_POINTS = 20;
    const DASHED_LEGEND_ICON = "path://M0,0h6v6h-6z M8,0h6v6h-6z";
    const SERIES_COLORS = ["primary", "tertiary", "secondary", "info", "warning", "success", "error"];

    const LAYOUTS = {
        small: { fontSize: 10, lineWidth: 3, rightSpace: 12, valuePadding: 0.35, valueTicks: 3, timeTicks: 4 },
        medium: { fontSize: 12, lineWidth: 4, rightSpace: 24, valuePadding: 0.2, valueTicks: 5, timeTicks: 6 },
        large: { fontSize: 13, lineWidth: 4, rightSpace: 24, valuePadding: 0.14, valueTicks: 5, timeTicks: 6 }
    };

    const instances = new Map();

    function createColorReader(element) {
        const style = getComputedStyle(element);

        return (name) => style.getPropertyValue(`--mud-palette-${name}`).trim();
    }

    function readPoints(bytes) {
        return new Float64Array(bytes.slice().buffer);
    }

    function findFirstIndexFrom(points, time) {
        let low = 0;
        let high = points.length / 2;

        while (low < high) {
            const middle = (low + high) >> 1;

            if (points[middle * 2] < time) {
                low = middle + 1;
            } else {
                high = middle;
            }
        }

        return low * 2;
    }

    function splitAtPauses(points, maximumGap) {
        const segments = [];
        let start = null;

        for (let index = 0; index <= points.length; index += 2) {
            const hasValue = index < points.length && !Number.isNaN(points[index + 1]);
            const isAfterPause = maximumGap !== null && points[index] - points[index - 2] > maximumGap;

            if (start !== null && (!hasValue || isAfterPause)) {
                segments.push(points.subarray(start, index));
                start = null;
            }

            if (hasValue && start === null) {
                start = index;
            }
        }

        return segments;
    }

    function findExtremes(points, start, end) {
        let highest = null;
        let lowest = null;

        for (let index = findFirstIndexFrom(points, start); index < points.length && points[index] <= end; index += 2) {
            const value = points[index + 1];

            if (Number.isNaN(value)) {
                continue;
            }

            if (highest === null || value > points[highest + 1]) {
                highest = index;
            }

            if (lowest === null || value < points[lowest + 1]) {
                lowest = index;
            }
        }

        return [highest, lowest].map((index) => index === null ? null : [points[index], points[index + 1]]);
    }

    function findNearestValue(points, time) {
        const next = findFirstIndexFrom(points, time);
        const isPreviousNearest = next === points.length || time - points[next - 2] < points[next] - time;

        return points[(isPreviousNearest ? next - 2 : next) + 1] ?? NaN;
    }

    function getVisibleRange({ start, end, zoom }) {
        return [zoom.start, zoom.end].map((percent) => start + (end - start) * percent / 100);
    }

    function isZoomed(instance) {
        return instance.zoom.start > 0 || instance.zoom.end < 100;
    }

    function getRevealedPart(instance) {
        const [visibleStart, visibleEnd] = getVisibleRange(instance);
        const segments = instance.series.flatMap((item) => [item.segments[0], item.segments.at(-1)]).filter(Boolean);
        const first = Math.min(...segments.map((segment) => segment[0]));
        const last = Math.max(...segments.map((segment) => segment.at(-2)));

        return [first, last].map((time) => Math.min(1, Math.max(0, (time - visibleStart) / (visibleEnd - visibleStart))));
    }

    function createRevealEasing(instance) {
        return (progress) => {
            if (progress === 1) {
                return 1;
            }

            const [start, end] = getRevealedPart(instance);

            return start + (end - start) * (1 - (1 - progress) ** 2);
        };
    }

    function isVisible(instance, series) {
        return instance.legendSelection[series.name] !== false;
    }

    function isNearRightEdge(instance, time) {
        const [visibleStart, visibleEnd] = getVisibleRange(instance);

        return (visibleEnd - time) / (visibleEnd - visibleStart) * instance.chart.getWidth() < MARKER_HALF_WIDTH;
    }

    function createMarker(instance, series, point, color, labelPosition) {
        const alignment = isNearRightEdge(instance, point[0]) ? { align: "right", offset: [MARKER_OVERHANG, 0] } : {};

        return {
            coord: point,
            itemStyle: { color: instance.readColor("surface"), borderColor: color, borderWidth: 3 },
            label: {
                ...alignment,
                formatter: () => series.numberFormat.format(point[1]),
                position: labelPosition,
                backgroundColor: color
            }
        };
    }

    function createMarkers(instance) {
        const visibleSeries = instance.series.filter((item) => isVisible(instance, item));

        if (!instance.options.showHighestAndLowest || visibleSeries.length !== 1) {
            return [];
        }

        const [series] = visibleSeries;
        const [highest, lowest] = findExtremes(series.points, ...getVisibleRange(instance));

        if (highest === null) {
            return [];
        }

        const markers = [createMarker(instance, series, highest, instance.readColor("tertiary"), "top")];

        if (lowest[1] !== highest[1]) {
            const spaceBelow = LAYOUTS[instance.options.size].valuePadding * 0.7;
            const valueRange = series.maximumValue ?? highest[1] - lowest[1];
            const isOnFloor = lowest[1] >= 0 && lowest[1] < valueRange * spaceBelow;

            markers.push(createMarker(instance, series, lowest, instance.readColor("secondary"), isOnFloor ? "top" : "bottom"));
        }

        return markers;
    }

    function createMarkerSeries(instance) {
        const { start, end, options, readColor } = instance;

        return {
            id: "markers",
            type: "line",
            data: [[start, null], [end, null]],
            showSymbol: false,
            silent: true,
            tooltip: { show: false },
            z: 4,
            markPoint: {
                data: createMarkers(instance),
                silent: true,
                symbol: "circle",
                symbolSize: 9,
                label: {
                    show: true,
                    distance: 8,
                    padding: [6, 8],
                    borderRadius: 4,
                    color: readColor("surface"),
                    fontSize: LAYOUTS[options.size].fontSize,
                    fontWeight: "bold"
                }
            }
        };
    }

    function createHistoryBarSeries(instance) {
        const { start, end, series, options } = instance;

        if (!options.showHistoryBar || series.length === 0) {
            return [];
        }

        const [{ name, points }] = series;
        const data = new Float64Array(points.length + 4);

        data.set([start, NaN]);
        data.set(points, 2);
        data.set([end, NaN], points.length + 2);

        return [{
            id: "history-bar",
            type: "line",
            name,
            data,
            sampling: "lttb",
            symbol: "none",
            silent: true,
            tooltip: { show: false },
            lineStyle: { opacity: 0 }
        }];
    }

    function createLineSeries(instance, { name, color, isDashed, segments }) {
        const layout = LAYOUTS[instance.options.size];
        const width = instance.series.length === 1 ? layout.lineWidth : layout.lineWidth - 1;

        return segments.map((segment, index) => {
            const isSinglePoint = segment.length === 2;

            return {
                id: `${name}-${index}`,
                type: "line",
                name,
                data: segment,
                sampling: "minmax",
                smooth: LINE_SMOOTHNESS,
                showSymbol: isSinglePoint,
                symbol: "circle",
                symbolSize: isSinglePoint ? width + 3 : 9,
                z: 3,
                animationThreshold: Infinity,
                animationEasing: createRevealEasing(instance),
                itemStyle: { color },
                lineStyle: { color, width, type: isDashed ? [width * 4, width * 3] : "solid", cap: "round", join: "round" },
                emphasis: { disabled: true }
            };
        });
    }

    function createSeries(instance) {
        return [
            ...createHistoryBarSeries(instance),
            ...instance.series.flatMap((item) => createLineSeries(instance, item)),
            createMarkerSeries(instance)
        ];
    }

    function createDayTicks(instance) {
        const [visibleStart, visibleEnd] = getVisibleRange(instance);
        const dayCount = (visibleEnd - visibleStart) / DAY_DURATION;

        if (dayCount < 14 || dayCount > 150) {
            return null;
        }

        const ticks = [];
        const step = Math.ceil(dayCount / LAYOUTS[instance.options.size].timeTicks);
        const day = new Date(visibleStart);

        day.setHours(24, 0, 0, 0);

        while (day.getTime() < visibleEnd) {
            ticks.push(day.getTime());
            day.setDate(day.getDate() + step);
        }

        return ticks;
    }

    function createTimeAxis(instance) {
        const { start, end, options, readColor } = instance;
        const layout = LAYOUTS[options.size];

        return {
            type: "time",
            min: start,
            max: end,
            splitNumber: layout.timeTicks,
            axisLine: { show: false, onZero: false },
            axisTick: { show: false },
            splitLine: { show: false },
            axisLabel: {
                customValues: createDayTicks(instance),
                color: readColor("text-secondary"),
                fontSize: layout.fontSize,
                hideOverlap: true,
                formatter: { year: "{yyyy}", month: "{d} {MMM}", day: "{d} {MMM}", hour: "{HH}:{mm}", minute: "{HH}:{mm}" }
            }
        };
    }

    function createValueAxis(instance) {
        const { series, options, readColor } = instance;
        const layout = LAYOUTS[options.size];
        const color = readColor("text-secondary");
        const visibleSeries = series.filter((item) => isVisible(instance, item));
        const units = new Set(visibleSeries.map((item) => item.unit));
        const maximumValue = visibleSeries.length === 0 ? Infinity : Math.max(...visibleSeries.map((item) => item.maximumValue ?? Infinity));
        const isLimited = Number.isFinite(maximumValue);

        return {
            type: "value",
            name: units.size === 1 ? [...units][0] : "",
            nameGap: 14,
            nameTextStyle: { color, fontSize: layout.fontSize, align: "left" },
            scale: true,
            min: ({ min, max }) => min >= 0 && (isLimited || min < (max - min) * layout.valuePadding) ? 0 : null,
            max: ({ max }) => isLimited ? Math.max(max, maximumValue) : null,
            boundaryGap: [layout.valuePadding, layout.valuePadding],
            splitNumber: layout.valueTicks,
            interval: isLimited ? maximumValue / LIMITED_AXIS_PARTS : undefined,
            splitLine: { lineStyle: { color: readColor("lines-default"), width: 1 } },
            axisLabel: { color, fontSize: layout.fontSize }
        };
    }

    function createTooltip(instance, time) {
        const content = document.createElement("div");
        const header = document.createElement("div");

        header.textContent = instance.timeFormat.format(time);
        content.append(header);

        for (const series of instance.series) {
            const number = isVisible(instance, series) ? findNearestValue(series.points, time) : NaN;

            if (Number.isNaN(number)) {
                continue;
            }

            const row = document.createElement("div");
            const line = document.createElement("span");
            const name = document.createElement("span");
            const value = document.createElement("strong");

            row.style.cssText = "display: flex; align-items: center; gap: 8px; margin-top: 4px;";
            line.style.cssText = `width: 14px; border-top: 3px ${series.isDashed ? "dashed" : "solid"} ${series.color};`;
            value.style.marginLeft = "auto";
            name.textContent = series.name;
            value.textContent = `${series.numberFormat.format(number)} ${series.unit}`;
            row.append(line, name, value);

            content.append(row);
        }

        return content.childElementCount > 1 ? content : "";
    }

    function createDataZoom(instance) {
        const { zoom, options, readColor } = instance;
        const lineColor = instance.series[0]?.color ?? readColor("primary");
        const pointCount = Math.max(MINIMUM_ZOOMED_POINTS, ...instance.series.map((item) => item.points.length / 2));
        const minSpan = 100 * MINIMUM_ZOOMED_POINTS / pointCount;
        const dataZoom = [{
            type: "inside",
            start: zoom.start,
            end: zoom.end,
            minSpan,
            moveOnMouseMove: isZoomed(instance),
            preventDefaultMouseMove: isZoomed(instance)
        }];

        if (options.showHistoryBar) {
            const shadow = (opacity) => ({
                lineStyle: { color: lineColor, opacity, width: 1.5 },
                areaStyle: { color: lineColor, opacity: opacity / 4 }
            });

            dataZoom.push({
                type: "slider",
                start: zoom.start,
                end: zoom.end,
                minSpan,
                left: 24,
                right: 24,
                bottom: 4,
                height: 22,
                showDetail: false,
                brushSelect: false,
                borderColor: "transparent",
                borderRadius: 6,
                backgroundColor: "rgba(119, 107, 231, 0.05)",
                fillerColor: "rgba(119, 107, 231, 0.14)",
                dataBackground: shadow(0.4),
                selectedDataBackground: shadow(0.9),
                handleStyle: { color: lineColor, borderColor: lineColor },
                emphasis: {
                    handleStyle: { color: readColor("text-primary"), borderColor: readColor("text-primary") }
                }
            });
        }

        return dataZoom;
    }

    function createOption(instance) {
        const { options, series, readColor } = instance;
        const layout = LAYOUTS[options.size];
        const hasLegend = series.length > 1;
        const hasUnits = series.some((item) => item.unit !== "");
        const needsMarkerSpace = options.showHighestAndLowest && series.some((item) => item.maximumValue !== null);
        const topSpace = needsMarkerSpace ? MARKER_SPACE : hasUnits ? UNIT_SPACE : 12;

        return {
            animation: !window.matchMedia("(prefers-reduced-motion: reduce)").matches,
            animationDuration: REVEAL_DURATION,
            animationDurationUpdate: 0,
            textStyle: { fontFamily: getComputedStyle(instance.element).fontFamily },
            grid: {
                left: 4,
                right: layout.rightSpace,
                top: (hasLegend ? LEGEND_SPACE : 0) + topSpace,
                bottom: options.showHistoryBar ? HISTORY_BAR_SPACE : 4,
                outerBoundsMode: "same",
                outerBoundsContain: "axisLabel"
            },
            legend: {
                show: hasLegend,
                type: "scroll",
                top: 0,
                left: 0,
                itemWidth: 14,
                itemHeight: 6,
                itemGap: 18,
                data: series.map(({ name, isDashed }) => ({ name, icon: isDashed ? DASHED_LEGEND_ICON : "roundRect" })),
                selected: instance.legendSelection,
                textStyle: { color: readColor("text-primary"), fontSize: layout.fontSize },
                inactiveColor: readColor("text-disabled"),
                pageIconColor: readColor("text-primary"),
                pageIconInactiveColor: readColor("text-disabled"),
                pageTextStyle: { color: readColor("text-secondary") }
            },
            tooltip: {
                trigger: "axis",
                confine: true,
                backgroundColor: readColor("surface"),
                borderColor: readColor("primary"),
                borderWidth: 1,
                textStyle: { color: readColor("text-primary"), fontSize: 12 },
                axisPointer: { lineStyle: { color: readColor("primary"), type: "solid", opacity: 0.6 } },
                formatter: (items) => createTooltip(instance, items[0].axisValue)
            },
            xAxis: createTimeAxis(instance),
            yAxis: createValueAxis(instance),
            dataZoom: createDataZoom(instance),
            series: createSeries(instance)
        };
    }

    function scheduleRefresh(instance, hasNewPoints = false) {
        instance.hasNewPoints ||= hasNewPoints;

        if (instance.animationFrame !== null) {
            return;
        }

        const refresh = () => {
            if (performance.now() < instance.revealEnd) {
                instance.animationFrame = requestAnimationFrame(refresh);
                return;
            }

            const option = {
                xAxis: createTimeAxis(instance),
                yAxis: createValueAxis(instance),
                dataZoom: createDataZoom(instance),
                series: instance.hasNewPoints ? createSeries(instance) : [createMarkerSeries(instance)]
            };

            instance.chart.setOption(option, { replaceMerge: instance.hasNewPoints ? ["series"] : [] });
            instance.animationFrame = null;
            instance.hasNewPoints = false;
        };

        instance.animationFrame = requestAnimationFrame(refresh);
    }

    function fitToElement({ element, chart }) {
        if (element.clientWidth === chart.getWidth() && element.clientHeight === chart.getHeight()) {
            return false;
        }

        chart.resize();

        return true;
    }

    function create(element) {
        const instance = {
            element,
            chart: window.echarts.init(element),
            timeFormat: new Intl.DateTimeFormat(undefined, { dateStyle: "medium", timeStyle: "medium", hourCycle: "h23" }),
            zoom: { start: 0, end: 100 },
            legendSelection: {},
            animationFrame: null,
            revealEnd: 0,
            hasNewPoints: false
        };

        instance.chart.on("datazoom", (event) => {
            const { start, end } = event.batch ? event.batch[0] : event;

            instance.zoom = { start, end };
            scheduleRefresh(instance);
        });

        instance.chart.on("legendselectchanged", (event) => {
            instance.legendSelection = event.selected;
            scheduleRefresh(instance);
        });

        element.addEventListener("wheel", (event) => {
            if (event.deltaY > 0 && !isZoomed(instance)) {
                event.stopPropagation();
            }
        }, { capture: true, passive: true });

        instance.resizeObserver = new ResizeObserver(() => {
            if (fitToElement(instance)) {
                scheduleRefresh(instance);
            }
        });

        instance.resizeObserver.observe(element);
        instances.set(element, instance);

        return instance;
    }

    function assignColors(series, readColor) {
        const unusedColors = SERIES_COLORS.filter((name) => !series.some((item) => item.color === name));
        let automaticColorCount = 0;

        return series.map((item) => {
            const name = item.color ?? unusedColors[automaticColorCount++ % unusedColors.length] ?? SERIES_COLORS[0];

            return { ...item, color: readColor(name) };
        });
    }

    function updateTimeRange(instance) {
        const { options, series } = instance;
        const filledSeries = series.filter((item) => item.points.length > 0);

        instance.start = Math.min(options.start, ...filledSeries.map((item) => item.points[0]));
        instance.end = Math.max(options.end, ...filledSeries.map((item) => item.points.at(-2)));
    }

    function setPoints(series, points) {
        series.points = points;
        series.segments = splitAtPauses(points, series.maximumGap);
    }

    function render(element, options, series) {
        if (!element.isConnected) {
            return;
        }

        const instance = instances.get(element) ?? create(element);
        const isSameRange = instance.options?.start === options.start && instance.options?.end === options.end;

        instance.options = options;
        instance.readColor = createColorReader(element);
        instance.series = assignColors(series, instance.readColor).map((item) => ({
            ...item,
            numberFormat: new Intl.NumberFormat(undefined, { maximumFractionDigits: item.decimalPlaces })
        }));
        instance.series.forEach((item) => setPoints(item, readPoints(item.points)));
        instance.legendSelection = Object.fromEntries(series.map(({ name }) => [name, instance.legendSelection[name] !== false]));
        updateTimeRange(instance);

        if (!isSameRange) {
            instance.zoom = { start: 0, end: 100 };
            instance.chart.clear();
        }

        fitToElement(instance);
        instance.chart.setOption(createOption(instance), true);
        instance.revealEnd = performance.now() + REVEAL_DURATION;
    }

    function append(element, start, end, time, values) {
        const instance = instances.get(element);

        if (!instance) {
            return;
        }

        instance.options = { ...instance.options, start, end };

        instance.series.forEach((series, index) => {
            const remainingPoints = series.points.subarray(findFirstIndexFrom(series.points, start));
            const points = new Float64Array(remainingPoints.length + 2);

            points.set(remainingPoints);
            points.set([time, values[index] ?? NaN], remainingPoints.length);
            setPoints(series, points);
        });

        const { start: previousStart, end: previousEnd, zoom } = instance;

        updateTimeRange(instance);

        if (zoom.end < 100) {
            const duration = instance.end - instance.start;
            const visibleStart = previousStart + (previousEnd - previousStart) * zoom.start / 100;
            const zoomStart = Math.max(0, 100 * (visibleStart - instance.start) / duration);

            instance.zoom = { start: zoomStart, end: Math.min(100, zoomStart + zoom.end - zoom.start) };
        }

        scheduleRefresh(instance, true);
    }

    function dispose(element) {
        const instance = instances.get(element);

        if (!instance) {
            return;
        }

        cancelAnimationFrame(instance.animationFrame);
        instance.resizeObserver.disconnect();
        instance.chart.dispose();
        instances.delete(element);
    }

    window.smoothLineChart = { render, append, dispose };
})();
