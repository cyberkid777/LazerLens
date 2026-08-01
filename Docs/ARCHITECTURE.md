\# ARCHITECTURE.md



\# OsuMetric Architecture



This document describes the high-level architecture of the GUI application.



The project should follow MVVM.



The codebase should remain modular and easy to extend.



\---



\# Projects



OsuMetric.Desktop

&#x20;   Avalonia UI



OsuMetric.Core

&#x20;   Models

&#x20;   Services

&#x20;   Interfaces

&#x20;   ViewModels



OsuMetric.Engine

&#x20;   Existing exporter

&#x20;   Beatmap analyzers

&#x20;   Replay analyzers

&#x20;   Skill profiler

&#x20;   Performance analyzers



\---



\# Layers



Presentation



↓



ViewModels



↓



Services



↓



Engine



↓



Exported JSON



No View may directly access JSON files.



Everything goes through services.



\---



\# Services



ScoreService



Loads exported scores.



Provides filtering.



Provides sorting.



Provides searching.



Caches loaded data.



\---



BeatmapService



Loads beatmap backgrounds.



Loads audio previews.



Loads beatmap metadata.



Provides async image loading.



Caches textures.



\---



MusicService



Responsible for music playback.



Only one song may play.



Supports



Play



Pause



Resume



Fade In



Fade Out



Volume



\---



PlayerProfileService



Loads player profile.



Aggregates skills.



Aggregates statistics.



Provides dashboard data.



\---



ReplayService



Reserved for future replay viewer.



No implementation required yet.



\---



SettingsService



Stores user preferences.



Theme



Language



Volume



Animation Speed



Cache



\---



NavigationService



Page navigation.



Should support



Navigate



Back



Forward



Deep links



\---



\# ViewModels



MainWindowViewModel



Owns



Sidebar



Header



CurrentPage



Player



MusicPlayer



\---



DashboardViewModel



Recent Scores



Charts



Statistics



Skill Radar



Recommendations



\---



LibraryViewModel



Search



Filters



Sorting



Visible Scores



Selected Score



\---



ScoreDetailsViewModel



Current Score



Charts



Replay Metrics



Beatmap Info



Skill Analysis



Music



\---



PlayerProfileViewModel



Radar



History



Statistics



Achievements



\---



SettingsViewModel



Application Settings



\---



\# Models



Never modify exported models.



ExportScore



ScoreAnalysis



PlayerProfile



BeatmapExport



SkillProfile



Use adapters if UI needs extra fields.



\---



\# Async Rules



Every expensive operation must be async.



Image loading.



Music loading.



Searching.



Filtering.



Statistics.



Never block UI thread.



\---



\# Caching



Background images.



Audio.



Parsed JSON.



Generated thumbnails.



Skill summaries.



Use memory cache.



\---



\# Virtualization



Score list must support



100,000+



entries.



Never create every card.



Only visible cards.



\---



\# Theme



Dark theme only for now.



Accent color



osu! pink



Rounded corners



Modern shadows



Blur where appropriate.



\---



\# Error Handling



Never crash.



Display friendly messages.



Log exceptions.



Continue working whenever possible.



\---



\# Future



Replay Viewer



Collections



Cloud Sync



Plugins



Achievements



Multiple Profiles



Skin Support



Localization

