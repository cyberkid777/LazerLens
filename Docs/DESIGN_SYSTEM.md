\# DESIGN\_SYSTEM.md



\# OsuMetric Design System



Version 1.0



This document defines the visual language of OsuMetric.



The goal is to create an application that feels modern, smooth and premium.



Visual inspiration:



\- osu!lazer

\- Spotify Desktop

\- Discord

\- Steam Library

\- JetBrains IDEs



Avoid the appearance of enterprise software or spreadsheet applications.



\---



\# Design Philosophy



The interface should emphasize:



\- Content first

\- Smooth motion

\- Clean hierarchy

\- Rich visuals

\- Minimal clutter



Every element should have a clear purpose.



Information density should be high without becoming overwhelming.



\---



\# Theme



Dark only.



No light theme.



Backgrounds should never be completely black.



Use subtle differences between layers instead of borders.



\---



\# Color Palette



\## Background



Window Background



\#15171C



Secondary Background



\#1B1E24



Card Background



\#20242B



Elevated Card



\#252A33



Popup Background



\#2B3038



\---



\## Accent



Primary Accent



\#FF66AA



Secondary Accent



\#4FC3F7



Success



\#5DD39E



Warning



\#FFC857



Danger



\#FF5D73



\---



\## Text



Primary



\#FFFFFF



Secondary



\#C9CDD3



Muted



\#9198A4



Disabled



\#666D78



\---



\# Typography



Primary Font



Inter



Fallback



Segoe UI



\---



Heading



28 px



SemiBold



\---



Section Title



22 px



SemiBold



\---



Card Title



18 px



Medium



\---



Normal Text



14 px



Regular



\---



Caption



12 px



Regular



Muted Color



\---



Numbers



Use tabular figures whenever possible.



\---



\# Corner Radius



Buttons



10



Cards



14



Dialogs



16



Charts



12



Images



14



Profile Picture



50%



\---



\# Shadows



Cards



Soft shadow



Blur



12



Opacity



15%



Hover



Blur



18



Opacity



22%



Dialogs



Blur



24



Opacity



30%



\---



\# Spacing



Tiny



4



Small



8



Normal



16



Large



24



Extra Large



32



Section Gap



48



Never use arbitrary spacing.



\---



\# Animations



Animations should feel soft.



Preferred easing



EaseOutCubic



\---



Hover



Duration



150 ms



Scale



1.00 → 1.03



Shadow



Increase slightly



Brightness



+5%



\---



Card Click



Duration



120 ms



Scale



1.03 → 0.99 → 1.00



\---



Fade



Duration



180 ms



Opacity



0 → 1



\---



Page Transition



Duration



220 ms



Fade



Slide



12 px



\---



Sidebar



Expand



200 ms



Collapse



180 ms



\---



Dialogs



Fade



Scale



0.97 → 1.00



\---



Charts



Series animation



300 ms



Tooltip fade



100 ms



\---



Loading Skeleton



Opacity pulse



1.0 → 0.6



Duration



900 ms



Infinite



\---



\# Buttons



Primary Button



Filled



Accent color



Rounded



Hover animation



Shadow



\---



Secondary Button



Filled



Card color



Thin border



Hover brightness



\---



Icon Button



Square



40x40



Rounded



Hover background



Tooltip required



\---



Danger Button



Red



Confirmation dialog required



\---



\# Cards



Cards are the primary UI component.



Every card should contain:



Background



Rounded corners



Soft shadow



Hover animation



Padding



16 px



\---



Hover State



Scale



1.03



Shadow



Increase



Background



Slightly brighter



Cursor



Pointer



\---



Selection



Accent border



Glow



Persistent until deselected



\---



\# Beatmap Card



Contains



Background image



Gradient overlay



Title



Artist



Difficulty



Stars



Accuracy



Mods



PP



Date



Hover actions



Play Music



Open Details



Favorite



\---



\# Charts



Use LiveCharts2.



Animations enabled.



Smooth lines.



Rounded points.



Interactive tooltips.



Zoom support where appropriate.



Crosshair optional.



\---



\# Icons



Use Fluent Icons.



Avoid mixing icon packs.



Icon size



16



20



24



Only



\---



\# Lists



Avoid traditional tables.



Prefer card collections.



Virtualization required.



Infinite scrolling preferred.



\---



\# Scrollbars



Thin.



Rounded.



Auto-hide.



Fade animation.



\---



\# Tooltips



Every icon should have a tooltip.



Tooltips appear after



300 ms



Fade animation



100 ms



\---



\# Images



Beatmap backgrounds



16:9



Rounded corners



Fade in



Lazy loaded



Cached



\---



Missing Image



Blurred placeholder



Music note icon



\---



\# Loading



Skeleton loading.



Avoid spinners when possible.



Skeletons should match final layout.



\---



\# Empty States



Every empty page should have:



Illustration



Title



Description



Action button



Never show empty white space.



\---



\# Error States



Friendly message.



Retry button.



Technical details hidden by default.



\---



\# Audio Player



Always docked.



Compact.



Bottom of window.



Contains



Play



Pause



Seek



Volume



Current Time



Song Title



Beatmap



Background thumbnail



\---



\# Dashboard Widgets



Widgets are cards.



Examples



Recent Scores



Top Skills



Skill Radar



Accuracy Trend



PP Trend



Favorite Mods



Recent Activity



\---



\# Graph Style



Rounded corners.



Smooth animation.



Minimal grid lines.



Accent-colored series.



Rich hover information.



\---



\# Visual Hierarchy



1\. Beatmap artwork



2\. Score



3\. Skill information



4\. Metadata



5\. Technical values



The user's performance should always be the focus.



\---



\# Consistency



Every page should reuse existing components.



Never redesign a button for one page.



Never create duplicate card styles.



One design language across the entire application.



\---



\# Overall Feeling



The application should feel like a polished desktop application built by a professional studio.



Not a developer tool.



Not a statistics viewer.



Not a spreadsheet.



It should encourage exploration of gameplay, statistics and improvement while remaining visually pleasant and highly responsive.

