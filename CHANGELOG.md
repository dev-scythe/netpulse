## 1.2.2.5
- Reuse dashboard graph point buffers between renders instead of allocating two new point arrays on every redraw.
- Cache and freeze graph pens once rather than constructing grid and trace pens on each render.
- Release graph point buffers together with samples when the dashboard closes.
- This targets avoidable managed allocations and rendering churn; it does not guarantee a specific working-set or private-bytes reduction.

## 1.2.2.4
- Vertically nudged the complete taskbar meter group while preserving its internal layout; reduced vector arrow dimensions and stroke by about 10%.
- Made dashboard close immediately stop queued UI refreshes, detach runtime updates, clear graph samples, and release the window content tree.
- Added cleanup lifecycle checkpoints with before/after process and CLR metrics to the existing opt-in diagnostics log.

## 1.2.2.3
- Instantiate Advanced Diagnostics only when enabled; normal startup no longer creates the diagnostics logger or its Process wrapper.
- Dispose and release the logger when diagnostics are turned off; preserve opt-in logging and dashboard lifecycle events.

## 1.2.2.2
- Cached dashboard meter-selector theme brushes and only reapplied them when the system theme changes.
- Coalesced queued dashboard refreshes and reduced graph trace allocations.

## 1.2.2.1
- Fixed missing System.IO import in Advanced Diagnostics logger.

## 1.2.2
- Consolidated diagnostics into Advanced Settings, collapsed by default and disabled by default.
- Added process/CLR memory, allocation rate, GC, thread, handle, GDI/USER resource and lifecycle event logging.
- Added environment/session metadata, unclean-session detection, CSV export and log rotation (10 recent session files; 5 MB per file).
- Added application and dashboard lifecycle events. No network destinations or browsing activity are collected.

## 1.2.1
- Added opt-in diagnostics logging at five-second intervals, including working set, private bytes, managed heap, GC counts, thread count, handle count, and dashboard state.
- Diagnostics continue while the dashboard is closed and can be exported as CSV from the dashboard.
- Diagnostics are disabled by default and write only local process-performance metrics.

## 1.2.0
- Removed peak speed logging, peak timestamps, peak cards, and reset controls.
- Kept live throughput monitoring, the 60-second graph, meter styles, and startup preference.
- Reduced recurring UI allocations by caching frozen taskbar brushes and simplifying graph point generation.

## 1.1.3
- Reduced combined-meter arrow dimensions and stroke thickness equally.
- Tightened taskbar host width and increased host/widget height for improved vertical centering.
- Added a subtle translucent hover and pressed highlight without a white overlay or border.
- Added balanced internal vertical padding while keeping content centered.

## 1.1.2
- Reduced taskbar widget preferred width and removed excess horizontal space.
- Removed the default button hover/tooltip surface so the meter stays transparent on hover.
- Made speed readings bold and slightly reduced arrow thickness and size.

# Changelog

## 1.1.1
- Reworked the combined taskbar meter with matching thick vector stick arrows, slight opposing vertical offsets, compact sizing, and a clearer gap before the speed value.
- Removed the separate taskbar pill background so the meter blends into the Windows taskbar surface.
- Added matching vector arrows to dual-speed mode.
- Improved meter selector item styling and light/dark contrast.
- Rotated the supplied NetPulse logo and application icon 90 degrees clockwise.

# Changelog

## 1.1.0

- Added Combined taskbar meter (default): one combined throughput number with download/upload activity arrows.
- Added Dual taskbar meter option in the dashboard.
- Reduced taskbar host width and compacted meter spacing; removed explanatory widget text.
- Taskbar meter follows the Windows system light/dark theme.
- Added the supplied NetPulse pulse mark, rotated 90 degrees clockwise, as the dashboard and executable icon.
- Reduced traffic sampling frequency to once per second and cached active network interfaces for 15 seconds.
- Reduced graph history to 60 one-second samples (one minute).
- Batched peak-record persistence to avoid frequent disk writes.
- Kept the dashboard, live graph, optional peak logging, and sign-in launch feature.

## Notes

Resource usage must be measured on the target Windows machine. WPF has baseline memory overhead; these changes reduce avoidable polling, allocations, redraws and disk activity, but do not guarantee a particular RAM or CPU figure.