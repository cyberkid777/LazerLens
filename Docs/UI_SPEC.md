\# UI\_SPEC.md



\# OsuMetric User Interface Specification



Version 1.0



This document describes every screen, layout and interaction of the OsuMetric desktop application.



The application should feel modern, fluid and enjoyable to explore.



The UI should encourage users to browse their scores rather than simply display statistics.



\---



\# Window Layout



The application consists of four main areas.



┌──────────────────────────────────────────────────────────────┐

│ Sidebar │ Header │

├───────────────┬──────────────────────────────────────────────┤

│               │                                              │

│ Navigation    │               Active Page                    │

│               │                                              │

│               │                                              │

│               │                                              │

├───────────────┴──────────────────────────────────────────────┤

│ Music Player                                         Status │

└──────────────────────────────────────────────────────────────┘



\---



\# Sidebar



Width



Collapsed



70 px



Expanded



240 px



Contains



• Logo



• Dashboard



• Scores



• Beatmaps



• Statistics



• Player Profile



• Settings



Hover expands icons smoothly.



Current page is highlighted with accent color.



\---



\# Header



Contains



Page Title



Search Box



Quick Actions



Settings Button



Profile Button



Header remains fixed while scrolling.



\---



\# Dashboard



Purpose



Provide a beautiful overview of the player's profile.



Layout



Recent Activity



↓



Quick Statistics



↓



Charts



↓



Recent Scores



↓



Top Skills



↓



Recommendations



\---



\# Dashboard Hero



Top of page.



Contains



Player Name



Avatar



Total PP



Total Scores



Total Play Time



Favorite Ruleset



Favorite Mods



Animated background using current beatmap artwork.



\---



\# Quick Statistics



Displayed as cards.



Examples



Total Scores



Average Accuracy



Average PP



Highest PP



Best Accuracy



Favorite Star Rating



Average BPM



Average Combo Efficiency



Hover expands slightly.



\---



\# Skill Radar



Large interactive radar chart.



Shows



Aim



Speed



Precision



Reading



Stamina



Technical



Flow



Consistency



Hovering any point shows



Current value



Description



Maps contributing most



Recent improvement



\---



\# Activity Graph



Timeline.



Each point represents one score.



Hover displays



Beatmap



Accuracy



PP



Mods



Date



Stars



Click opens Score Details.



\---



\# Accuracy Trend



Smooth line chart.



Zoomable.



Can filter



7 days



30 days



90 days



All



\---



\# PP Trend



Same behavior as Accuracy Trend.



\---



\# Recent Scores



Horizontal carousel.



Card layout.



Each card displays



Beatmap background



Title



Difficulty



Stars



Accuracy



PP



Mods



Rank



Date



Music button



Click opens Score Details.



\---



\# Scores Page



Purpose



Browse every exported score.



Layout



Search



↓



Filters



↓



Sort



↓



Card Grid



Infinite scrolling.



Virtualized.



\---



\# Search



Instant.



Search by



Title



Artist



Mapper



Difficulty



Mods



Hash



Online ID



\---



\# Filters



Ruleset



Stars



Accuracy



PP



BPM



Length



AR



OD



CS



HP



Rank



Mods



Date



Passed



Favorite



Replay Available



Map Status



Each filter animates when enabled.



\---



\# Sorting



Newest



Oldest



Accuracy



PP



Stars



Length



BPM



Combo



Miss Count



Alphabetical



\---



\# Score Card



The primary reusable UI component.



Contains



Large beatmap background.



Gradient overlay.



Title.



Artist.



Difficulty.



Stars.



Accuracy.



PP.



Combo.



Mods.



Rank Badge.



Date.



Replay indicator.



Music button.



Favorite button.



Hover animation



Scale



Shadow



Brightness



\---



\# Context Menu



Right Click



Open Details



Play Music



Copy Beatmap ID



Copy Hash



Open Beatmap Folder



Open Replay



Favorite



\---



\# Music Preview



Every score card has a Play button.



Behavior



Only one track may play.



Fade between tracks.



Loading indicator.



Progress bar.



Volume control.



Continue playback while browsing.



\---



\# Score Details



Opens with fade animation.



Contains



Hero Header



↓



Statistics



↓



Skill Analysis



↓



Charts



↓



Beatmap Information



↓



Replay Metrics



↓



Timeline



\---



\# Hero Header



Large blurred beatmap background.



Title.



Artist.



Difficulty.



Stars.



Rank.



Accuracy.



PP.



Mods.



Music controls.



\---



\# Statistics Panel



Cards



Accuracy



PP



Combo



Misses



UR



Hit Error



Combo Efficiency



Perfect Rate



Great Rate



Miss Rate



LN Accuracy



Replay Quality



\---



\# Skill Analysis



Radar chart.



Bars.



Contribution percentages.



Primary Skill



Weakest Skill



Skill explanations.



Hover describes



How score was calculated.



\---



\# Performance Graphs



Accuracy distribution.



Hit offset graph.



Combo graph.



Timing consistency.



Judgement histogram.



Replay metrics if available.



\---



\# Beatmap Information



Artist



Title



Difficulty



Mapper



Length



BPM



Stars



Objects



AR



OD



CS



HP



Drain



Status



Online ID



Hash



\---



\# Replay Metrics



Visible only if replay exists.



UR



Mean Offset



Early Bias



Late Bias



Column Accuracy



Miss Pattern Analysis



Aim Stability



Tap Stability



Reading Stability



Technical Stability



Future



Replay Viewer Button



\---



\# Beatmaps Page



Displays unique beatmaps.



Grouped by difficulty.



Shows



Best Score



Play Count



Average Accuracy



Favorite Mods



Average Skill Contribution



\---



\# Statistics Page



Contains interactive charts.



Accuracy Histogram



Star Distribution



BPM Distribution



Skill Distribution



Play Time Heatmap



Session Length



Performance Calendar



Hover shows detailed values.



\---



\# Player Profile



Represents the player instead of individual scores.



Contains



Overall Skill Radar



Skill Evolution



Favorite Map Types



Favorite Mods



Average Session



Improvement Timeline



Strengths



Weaknesses



Recommendations



\---



\# Settings



Theme



Animations



Music Volume



Cache Size



Replay Analysis



Language



Export Folder



Database Location



Image Cache



Performance Mode



\---



\# Loading States



Skeleton cards.



Animated placeholders.



Never display blank content.



\---



\# Empty States



Illustration.



Explanation.



Suggested action.



\---



\# Error States



Friendly message.



Retry button.



Technical details hidden.



\---



\# Animations



Every page transition should fade.



Cards scale on hover.



Buttons brighten.



Charts animate.



Images fade.



Dialogs scale.



Tooltips fade.



Scrolling remains smooth.



\---



\# Performance Requirements



Support



100,000+ scores.



Scrolling must remain smooth.



Music must never stutter.



Background loading only.



Virtualization required.



\---



\# Future Features



Replay Viewer



Replay Timeline



Beatmap Preview



Collections



Online Sync



Compare Players



Plugin Support



Skin Preview



Achievement System



Custom Dashboards



Without redesigning the application.

