;; Components - The components of the catalogs, their sizes and the presets they draw
;; Copyright (C) 2026  Samuel Martineau
;;
;; This program is free software: you can redistribute it and/or modify
;; it under the terms of the GNU General Public License as published by
;; the Free Software Foundation, either version 3 of the License, or
;; (at your option) any later version.
;;
;; This program is distributed in the hope that it will be useful,
;; but WITHOUT ANY WARRANTY; without even the implied warranty of
;; MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
;; GNU General Public License for more details.
;;
;; You should have received a copy of the GNU General Public License
;; along with this program.  If not, see <https://www.gnu.org/licenses/>.
;;
;;-------------------------=={ End of Licence }==------------------------;;

;;-------------------------=={ Components }==------------------------;;

;;  The Components tab of the Manager (Agl-Components), AggioCad's Detail Component Manager:
;;  the components of the tool catalogs (Res\Catalogs, read and written by AggioCad.Core.dll,
;;  see Conventions\Catalogs.md) edited as presets: the preset of Quick Shape or Quick Draw
;;  each one draws, its material, its sizes. What the user changes goes to the user's own
;;  catalog. The previews and Draw are those of the tool palette (Agl-ToolPalette.lsp: its
;;  Agl:ToolPaletteSpec and Agl:ToolRun), turned on and loaded when needed.

;;  The Apps file of the tool palette, whose functions draw the components:
(setq *cmp:palette* "AggioCad\\Apps\\Draw\\Agl-ToolPalette.lsp")

;;;  T once the functions of the tool palette are defined: turned on in the Startup Suite
;;;  (asked to turn it on when it is off, when ask; never loaded without asking), then loaded
;;;  when its functions are not defined yet:
(defun Agl:ComponentsPalette (ask)
  (cond
    ((and Agl:ToolRun Agl:ToolPaletteSpec) T)
    ((not (or (Agl:SuiteFileOn-p *cmp:palette*)
              (and ask
                   (Agl:SuiteAsk (list "The Tool Palette (Agl-ToolPalette) is turned off in the Startup Suite."
                                       "The components are drawn by it: turn it on and load it?"
                                 )
                                 "Yes"
                                 "No"
                   )
                   (Agl:SuiteFileOn *cmp:palette*)
              )
          )
     )
     (if ask (princ "\nThe components need the Tool Palette (Agl-ToolPalette), turned off in the Startup Suite."))
     nil
    )
    ((and (Agl:SuiteFileLoad *cmp:palette*) Agl:ToolRun) T)
    (T (princ (strcat "\nThe components: " *cmp:palette* " could not be loaded.")) nil)
  )
)

;;;  The previews of the components of the catalogs, for the Components tab of the Manager:
;;;  ((id . spec) ...), each one at its first size, as the tool palette shows it (see
;;;  Agl:ToolPaletteSpecs):
(defun Agl:ComponentsSpecs (/ views ds res run)
  (Agl:ComponentsPalette nil)
  (setq views (Remote>>Agl:MaterialReadViews)
        ds    (Remote>>Agl:MaterialDrawScale)
  )
  ((lambda (*mt:drawscaleat*)
     (foreach id (Agl:CatalogComponents *agl:contents)
       (setq run (Agl:CatalogRun *agl:contents id)
             res (cons (cons id (if (and run Agl:ToolPaletteSpec) (Agl:ToolPaletteSpec run views) "")) res)
       )
     )
   )
    (if (equal ds 1.0 1e-9) 2.0 ds)
  )
  (reverse res)
)

;;;  Show the Components window (Res\Agl-Components.xaml, a tab of the Manager), AggioCad's
;;;  Detail Component Manager: the components of the catalogs edited as presets (their group,
;;;  the preset they draw, their material, their sizes). Shown by AggioCad.Windows.dll, the
;;;  components made into rows, read back, checked and written to the user's own catalog by
;;;  AggioCad.Core.dll (Agl:ComponentWindow: Installer\Windows\PresetTabs.cs,
;;;  Installer\Core\Data\ComponentTab.cs). The Lisp gives it the layer keys, then, asked once
;;;  when the window opens (status -3), the preview of each component (Agl:ComponentsSpecs);
;;;  8 shows the Preset Groups window on the groups of the materials. Saved while the tool
;;;  palette is shown: the palette is shown again on the catalogs saved. Returns the component
;;;  to draw on Draw (its row), nil on Save and Cancel:
(defun Agl:ComponentsDialog (/ file path tabs more res sta add once ren)
  (setq file "Agl-Components.xaml"
        path (Agl:WinFile file)
        tabs (Agl:WinTab-p file)
        more T
  )
  (cond
    ((not (and Agl:ComponentWindow Agl:CatalogComponents))
     (princ "\n--> The Components need AggioCad.Windows.dll and AggioCad.Core.dll (not blocked by SECURELOAD).")
     nil
    )
    ((not path) (princ (strcat "\n--> Window file not found: " file)) nil)
    (T
     (if tabs (setq *agl:wintab* nil))
     (while more
       (setq res  (Remote>>Agl:ManagerTimed "Window shown (Core)" 'Agl:ComponentWindow (list path (Agl:ComponentsCtx path tabs (if add add once))))
             sta  (car res)
             more nil
             add  nil
       )
       (cond
         ((= -3 sta)
          (if (Agl:ComponentsPalette nil)
            (progn
              (Agl:ToolPaletteNeeds "QuickDraw" nil)
              (Agl:ToolPaletteNeeds "QuickShape" nil)
            )
          )
          (setq once (list '("pats") (cons "specs" (Agl:ComponentsSpecs)))
                more T
          )
         )
         ((= 8 sta)
          (setq ren  (Remote>>Agl:GroupsDialogOf (cdr (assoc "counts" (cdr res))) "Material")
                add  (list '("resume" . T) (cons "renames" (if (listp ren) ren)))
                more T
          )
         )
       )
     )
     ;;  Another tab of the Manager picked (see *agl:wintabs* in AggioCad.mnl):
     (if (and tabs (= *agl:wintabcode* sta)) (setq *agl:wintab* (atoi (cond ((cdr (assoc "tab" (cdr res)))) ("0")))))
     (if (and (assoc "written" (cdr res)) Agl:ToolPaletteShown (Agl:ToolPaletteShown))
       (apply 'Agl:ToolPalette (cons *agl:contents (Agl:ToolPaletteSpecs)))
     )
     (if (= 1 sta) (cdr (assoc "shown" (cdr res))))
    )
  )
)

;;;  What the Components window gets from the Lisp at each call (see
;;;  Installer\Windows\PresetTabs.cs), on the window file path, with the tabs of the Manager
;;;  (tabs T), and more (the previews, what a button gives the window shown again):
(defun Agl:ComponentsCtx (path tabs more)
  (append
    (list (cons "contents" *agl:contents)
          (cons "vars" (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN")))
          (cons "shw" (cond ((getenv "DynalispPresetShowComponent")) ("")))
          (cons "keys" (mapcar 'car (Remote>>Agl:LayerKeyRead)))
    )
    more
    (list (cons "vals"
                (append (if tabs
                          (list (cons "tab/list" (nth 1 *agl:wintabs*))
                                (cons "tab" (itoa (nth 2 *agl:wintabs*)))
                                (cons "tab/title" (nth 3 *agl:wintabs*))
                                (cons "tab/place" (nth 4 *agl:wintabs*))
                                (cons "tab/event" (cond ((nth 5 *agl:wintabs*)) ("")))
                          )
                        )
                        (Agl:WinDocs path)
                )
          )
    )
  )
)

;;;  Draw the component shown on Draw of the Components window (its row), at its first size:
(defun Agl:ComponentsRun (row)
  (cond
    ((not (and row (/= "" (car row)))) (princ "\nSave the component first: Draw draws a component of the catalogs."))
    ((Agl:ComponentsPalette T) (Agl:ToolRun (car row) nil))
  )
)

;;-------------------------=={ Commands }==------------------------;;

;;; Components
;;; Opens the Components tab of the Manager: the components of the catalogs, their sizes and
;;; the presets they draw, edited, created and drawn.
(defun c:Agl-Components ()
  (Remote>>Agl:Manager "Components")
  (princ)
)

(princ)
