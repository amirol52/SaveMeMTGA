@echo off
cd /d "%~dp0"
csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize /r:System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll,System.IO.Compression.dll /resource:resources\Filters.json,filters /resource:resources\reader.zip,reader /resource:resources\GalleryCards.json,catalog /resource:resources\TRACKER-LICENSE,license /resource:resources\tracker-source.zip,source SaveMeMTGA.cs
