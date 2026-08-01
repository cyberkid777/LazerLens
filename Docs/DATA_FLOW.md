\# DATA\_FLOW.md



\# OsuMetric Data Flow



Version 1.0



This document describes how data moves through the application.



The UI must never communicate directly with the exporter or parser.



Everything passes through dedicated services.



\---



\# Overall Flow



osu!lazer



↓



Realm Database



↓



Exporter



↓



scores.json



analysis.json



player\_profile.json



↓



DataService



↓



Application Cache



↓



ViewModels



↓



Views



\---



\# Startup



Application starts.



↓



Load Settings



↓



Initialize Services



↓



Load JSON files



↓



Validate Data



↓



Create Cache



↓



Open Library



The application should become interactive as early as possible.



Heavy calculations should never block startup.



\---



\# Loading Scores



scores.json



↓



Deserialize



↓



ExportScore\[]



↓



Memory Cache



↓



LibraryViewModel



↓



Score Cards



Scores are loaded only once.



Searching and filtering work on cached objects.



\---



\# Loading Analysis



analysis.json



↓



Deserialize



↓



Dictionary<ScoreId, ScoreAnalysis>



↓



Merge with scores



↓



CachedScore



Every score card should have direct access to its analysis.



Avoid searching analysis lists repeatedly.



\---



\# Loading Player Profile



player\_profile.json



↓



Deserialize



↓



PlayerProfile



↓



Dashboard



↓



Statistics



↓



Charts



↓



Recommendations



\---



\# CachedScore



The UI should internally work with a combined object.



CachedScore



contains



ExportScore



ScoreAnalysis



Optional ReplayAnalysis



Optional BeatmapImage



Optional Audio



The original exported models should never be modified.



\---



\# Library Flow



User scrolls



↓



Visible score IDs



↓



Create missing cards



↓



Request background image



↓



Display placeholder



↓



Image loads



↓



Fade animation



Scrolling must remain smooth.



\---



\# Image Loading



Score Card



↓



BeatmapService



↓



Memory Cache?



↓



Yes



↓



Return image



No



↓



Disk



↓



Background Cache



↓



Fade In



Missing images should display a default background.



\---



\# Audio Loading



User presses Play



↓



MusicService



↓



Already loaded?



↓



Yes



↓



Play



No



↓



Load audio



↓



Cache



↓



Fade In



Only one track may play.



Starting another track automatically fades out the previous one.



\---



\# Search Flow



User types



↓



Debounce



↓



ScoreService.Search()



↓



Filtered Collection



↓



Virtualized List



↓



UI Refresh



Searching should never reload JSON.



\---



\# Filter Flow



User changes filter



↓



Filter Engine



↓



Filtered Collection



↓



Library updates



Multiple filters should work together.



\---



\# Sorting Flow



Current Collection



↓



Sort Engine



↓



Virtualized List



Sorting must never reload data.



\---



\# Opening Score Details



Click Score Card



↓



NavigationService



↓



ScoreDetailsViewModel



↓



Load additional assets



↓



Open Page



Heavy assets load asynchronously.



\---



\# Dashboard Flow



Player Profile



↓



Charts



↓



Recent Scores



↓



Recommendations



↓



Skill Radar



Everything comes from cached data.



\---



\# Statistics Flow



Cached Scores



↓



Statistics Engine



↓



Chart Data



↓



Interactive Charts



Hovering charts should never trigger recalculation.



\---



\# Future Replay Viewer



User opens replay



↓



ReplayService



↓



Replay Frames



↓



Timeline



↓



Playback Controls



↓



Visualization



No replay processing should happen inside the View.



\---



\# Error Handling



If JSON cannot be loaded



↓



Display message



↓



Offer Reload



↓



Keep application responsive



If an image fails



↓



Show placeholder



If music fails



↓



Disable play button



If replay is unavailable



↓



Hide replay section



\---



\# Performance Goals



Load UI quickly.



Avoid duplicate deserialization.



Never block the UI thread.



Keep all expensive resources cached.



Virtualize long lists.



Reuse ViewModels whenever possible.



Lazy-load assets only when needed.



\---



\# Guiding Principles



Views never know where data comes from.



ViewModels never read files directly.



Services own loading.



Services own caching.



Services own synchronization.



The Engine is completely independent from the GUI.



Future features should integrate without changing the overall data flow.

