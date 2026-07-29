# EitanSaveTool — Installation Guide

## What this add-in does

When you click **Save Design** (in the "EitanSaveTool" tab in Revit):

1. Reads the project name from the title of the currently open Revit file
2. Automatically finds the matching folder in `Q Dropbox/3D Projects`
3. Pulls the Design ID from the Qbiq add-in (if available)
4. Saves the file as `{ProjectName}_{DesignID}.rvt` inside the project folder

---

## Files needed

You need these 2 files (sent by Eitan):

- `EitanSaveTool.dll`
- `EitanSaveTool.addin`

---

## Installation steps

### 1. Close Revit

Make sure Revit is completely closed before installing.

### 2. Copy the files

Copy both files to this folder on your computer:

```
C:\Users\{your username}\AppData\Roaming\Autodesk\Revit\Addins\2024\
```

**Quick way to get there:** Open Windows Explorer, paste this path in the address bar and press Enter:

```
%APPDATA%\Autodesk\Revit\Addins\2024
```

### 3. Unblock the DLL

Windows may block DLL files downloaded from the internet. Before opening Revit:

1. Right-click on `EitanSaveTool.dll` → **Properties**
2. At the bottom of the window, check the **"Unblock"** checkbox
3. Click **OK**

> If you don't see the "Unblock" checkbox, the file is already unblocked — you're good to go.

### 4. Open Revit

When Revit opens, you'll see a new tab called **"EitanSaveTool"** in the ribbon.

---

## How to use it

1. Open the project in Revit
2. Open the Design in the Qbiq add-in
3. Click **Save Design** in the EitanSaveTool tab
4. The file is saved automatically to the correct Dropbox folder

> If the Design ID is not available from Qbiq, a field will appear to enter it manually.

---

## Requirements

- Revit 2024
- Dropbox with the `Q Dropbox/3D Projects` folder (detected automatically)
- Qbiq add-in installed (for automatic Design ID)

---

## Troubleshooting

**"No folder found in Dropbox for this project"**
The project folder in `Q Dropbox/3D Projects` must start with the same name as the project shown in the Revit file title. Check that the folder exists and the name matches.

**The EitanSaveTool tab doesn't appear**
Make sure both files are in the correct Addins folder and that Revit was restarted after copying them.

**"Could not load file or assembly" error on startup**
Windows blocked the DLL. Right-click `EitanSaveTool.dll` → Properties → check **Unblock** → OK → restart Revit.
