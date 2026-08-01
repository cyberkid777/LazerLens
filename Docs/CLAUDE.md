\# CLAUDE.md



\# OsuMetric Development Guide



This document defines the architecture, coding style and development rules for the OsuMetric project.



Claude Code should always follow these rules unless explicitly instructed otherwise.



\---



\# Project Goal



OsuMetric is a premium desktop application for analyzing osu! gameplay.



The application is \*\*NOT\*\* intended to look like a typical data viewer.



The application should feel closer to:



\- osu!lazer

\- Spotify Desktop

\- Steam Library

\- Discord



The interface should prioritize:



\- simplicity

\- readability

\- smooth animations

\- visual hierarchy

\- responsiveness



The application must remain fast even with tens of thousands of scores.



\---



\# Main Principles



\## Premium Feel



Every screen should feel polished.



Avoid generic controls.



Avoid empty white space without purpose.



Avoid visual noise.



Every animation should feel intentional.



\---



\## Cards over Tables



Never use DataGrid unless absolutely necessary.



Prefer Cards.



Cards should be the primary method of displaying information.



\---



\## Responsive UI



The UI must never freeze.



Every long-running operation must be asynchronous.



Examples:



\- loading beatmaps

\- loading backgrounds

\- replay parsing

\- image decoding

\- music loading

\- statistics generation



\---



\## Reusable Components



Never duplicate UI.



Create reusable UserControls whenever possible.



Example:



ScoreCard



instead of



Three different card implementations.



\---



\## MVVM



Strict MVVM.



No business logic inside Views.



Views only contain:



\- Layout

\- Styling

\- Animations

\- Bindings



Business logic belongs inside ViewModels or Services.



\---



\# Technology Stack



Framework



Avalonia UI



Pattern



MVVM



Toolkit



CommunityToolkit.Mvvm



Bindings



CompiledBindings



Dependency Injection



Microsoft.Extensions.DependencyInjection



Serialization



System.Text.Json



Charts



LiveCharts2



Icons



Fluent Icons



Music



ManagedBass



Image Loading



Async image loading



Caching



Memory cache



Disk cache



\---



\# Project Structure



OsuMetric.UI



Views/



ViewModels/



Models/



Services/



Controls/



Dialogs/



Converters/



Behaviors/



Animations/



Themes/



Resources/



Assets/



Helpers/



\---



\# Naming



Views



ScoreDetailsView



DashboardView



PlayerProfileView



ViewModels



ScoreDetailsViewModel



DashboardViewModel



Services



ReplayService



BeatmapService



ImageService



MusicService



ProfileService



Managers



CacheManager



ThemeManager



AudioManager



\---



\# ViewModels



Every ViewModel should inherit from



ObservableObject



Use



ObservableProperty



RelayCommand



AsyncRelayCommand



Never implement INotifyPropertyChanged manually.



\---



\# Async Rules



Use async everywhere.



Never block UI thread.



Never call



Task.Result



Never call



Task.Wait()



Never use Thread.Sleep()



Prefer



await



everywhere.



\---



\# Dependency Injection



All services must be registered through DI.



Never instantiate services directly inside ViewModels.



Bad



new BeatmapService()



Good



constructor injection



\---



\# Theme



Dark theme only.



No light theme is planned.



Colors must come from ResourceDictionary.



Never hardcode colors inside controls.



\---



\# Resource Dictionaries



Separate dictionaries.



Colors.xaml



Brushes.xaml



Typography.xaml



Spacing.xaml



Icons.xaml



Animations.xaml



Controls.xaml



\---



\# Animations



Animations should be subtle.



Preferred duration



120–220 ms



Avoid animations longer than



300 ms



Use easing.



Avoid linear animations.



Hover animation



Scale



Opacity



Shadow



Background brightness



\---



\# Images



Beatmap backgrounds



must load asynchronously.



Fade-in animation required.



Never block UI while decoding images.



Use memory cache.



Use disk cache.



\---



\# Music



Music playback must continue while browsing.



Only one global player.



Switching songs should fade.



Playback state belongs inside MusicService.



Views must not control audio directly.



\---



\# Performance



Target



60 FPS



Large collections must be virtualized.



Never create thousands of UI controls simultaneously.



Use ItemsRepeater or equivalent virtualization.



Avoid expensive converters.



Avoid unnecessary allocations.



\---



\# Charts



All charts should support



Hover



Tooltip



Zoom



Pan



Selection



Animations



Tooltips should display detailed information.



\---



\# Error Handling



Application should never crash because of



Missing beatmap



Missing replay



Missing audio



Corrupted database



Invalid JSON



Instead



Show placeholder



Log error



Continue working



\---



\# Logging



Important operations should be logged.



Loading beatmaps



Replay parsing



Music loading



Image cache



Export



Import



Errors



Warnings



\---



\# Code Style



Prefer small classes.



Prefer composition over inheritance.



Prefer immutable models where practical.



Avoid static state unless necessary.



Avoid magic numbers.



Always name constants.



Keep methods short.



\---



\# UI Rules



Everything should have breathing room.



Avoid crowded layouts.



Avoid nested ScrollView.



Avoid unnecessary borders.



Prefer rounded corners.



Prefer shadows over borders.



Do not imitate Excel.



\---



\# UX Rules



Hover should always provide feedback.



Buttons should never instantly appear.



Dialogs should animate.



Images should fade in.



Context menus should exist where useful.



Loading indicators should always be shown.



\---



\# Accessibility



Readable fonts.



High contrast.



Keyboard navigation.



Visible focus states.



Tooltips for icons.



\---



\# Future Features



The architecture should support:



Replay Viewer



Skin Preview



Map Collections



Player Comparison



Online Synchronization



Plugin System



Without major refactoring.



\---



\# Things To Avoid



Do not use DataGrid for score browsing.



Do not put business logic inside Views.



Do not block UI thread.



Do not duplicate controls.



Do not hardcode colors.



Do not hardcode dimensions.



Do not use code-behind except for platform-specific behavior.



Do not create giant ViewModels.



Do not tightly couple Services.



\---



\# Development Philosophy



When implementing new features:



1\. Build reusable components.

2\. Keep architecture clean.

3\. Maintain smooth animations.

4\. Prefer readability over cleverness.

5\. Optimize only when necessary.

6\. Always think about future extensibility.



The goal is not only to create an osu! analyzer.



The goal is to create a desktop application that feels modern, polished and enjoyable to use.

