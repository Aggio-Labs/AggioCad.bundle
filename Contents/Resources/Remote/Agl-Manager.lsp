;; Manager - The windows that set up the drawing tools, as the tabs of one window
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

;;  The Manager: the preset windows of the drawing tools (Quick Draw, Assembly Presets, Quick
;;  Shape, Materials, Hatch Presets, Components) as the tabs of one window, AggioCad - Manager.
;;  Each tab is the window of its tool as it is, shown by its function of AggioCad.Windows.dll
;;  (Agl:QuickDrawWindow..., Installer\Windows\PresetTabs.cs) and run by AggioCad.Core.dll,
;;  the Lisp of the tool giving it what only the Lisp has: the Manager shows the window of
;;  the tab picked with the tabs above it (*agl:wintabs*, see the Windows region of
;;  AggioCad.mnl and Installer\Windows\Engine\Tabs.cs). Another tab picked closes the window
;;  with *agl:wintabcode*: the tool saves what was edited in its tab, as Save, and the
;;  Manager shows the window of the tab picked, at the same place. Cancel or OK of a tab ends the Manager; Draw draws the preset of Quick
;;  Draw or Quick Shape, then shows the Manager again.
;;
;;  The window is modeless, so the user draws while it is open (Modeless of
;;  Installer\Windows\Engine\Tabs.cs): Remote>>Agl:Manager shows it and ends. A button that
;;  needs the Lisp (a tab, Save, Draw, an open button) leaves it open, disabled, and runs
;;  (Remote>>Agl:ManagerEvent key tab) at the command line, the command running cancelled
;;  first: the Lisp of the tab runs again as if it had just shown its window, and gets that
;;  button with the values of the window. The window it shows next replaces it in place.
;;
;;  A window opened from a tab (Materials from Quick Draw, Hatch Presets from Materials) is
;;  a sub-window of that tab, without tabs, and gives back to it what was picked.
;;
;;  The main commands of the tools open the Manager on their tab (c:Agl-QuickDraw,
;;  c:Agl-Materials...), c:Agl-Manager (Apps\Draw\Agl-Manager.lsp) on the tab shown last.
;;  The tabs listed are those of the Apps turned on in the Startup Suite, with the tab asked
;;  for; an App turned on is only autoloaded, so it is loaded the first time its tab is shown
;;  (Agl:SuiteFileLoad).
;;
;;    (Remote>>Agl:Manager key)   -> the Manager on the tab key ("QuickDraw", "Materials"...;
;;                                   nil: the tab shown last)
;;    (Remote>>Agl:ManagerOn key id) -> the same, its tab showing the preset id (the hatch
;;                                   preset of a tile of the Quick Draw Gallery)

;;  The tabs, in their order: (key title window app dialog run):
;;    key     the tab, as the commands name it
;;    title   its title in the row of tabs
;;    window  the window file of its tool (Res), the window that gets the tabs
;;    app     the Apps file of the tool (PATH of StartupSuite.csv): the tab is listed while
;;            it is turned on, and it is loaded when dialog is not defined yet
;;    dialog  the function that shows the window of the tool (no argument), and returns what
;;            to draw (nil: nothing)
;;    run     the function that draws what dialog returned (nil: the tool draws nothing)
(setq *agl:mgrtabs*
       '(("QuickDraw" "Quick Draw" "Agl-QuickDraw.xaml" "AggioCad\\Apps\\Draw\\Agl-QuickDraw.lsp" Agl:QuickDrawDialog Agl:QuickDrawRun)
         ("Assemblies" "Assembly Presets" "Agl-AssemblyPresets.xaml" "AggioCad\\Apps\\Draw\\Agl-QuickDraw.lsp" Agl:QuickDrawAsmManager nil)
         ("QuickShape" "Quick Shape" "Agl-QuickShape.xaml" "AggioCad\\Apps\\Draw\\Agl-QuickShape.lsp" Agl:QuickShapeDialog Agl:QuickShapeRun)
         ("Materials" "Materials" "Agl-Materials.xaml" "AggioCad\\Apps\\Draw\\Agl-Materials.lsp" Remote>>Agl:ManagerMaterials nil)
         ("HatchPresets" "Hatch Presets" "Agl-HatchPresets.xaml" "AggioCad\\Apps\\Draw\\Agl-HatchPresets.lsp" Remote>>Agl:ManagerHatchPresets nil)
         ("Components" "Components" "Agl-Components.xaml" "AggioCad\\Apps\\Draw\\Agl-Components.lsp" Agl:ComponentsDialog Agl:ComponentsRun)
        )
)

;;  The title of the window, and where it is kept (DynalispWindowPlaces, whatever its tab):
(setq *agl:mgrtitle* "AggioCad - Manager"
      *agl:mgrplace* "Agl-Manager"
)

;;  The tab shown last during the session:
(if (not *agl:mgrlast*) (setq *agl:mgrlast* "QuickDraw"))

;;;  The tabs of the Manager opened on the tab key: those of the Apps turned on, and key.
;;;  The index of the Startup Suite read once for all the tabs, as the startup of the drawing
;;;  checked it (Agl:SuiteFileOn-p for each tab listed the Apps files and checked the index
;;;  each time: 170 ms at each opening):
(defun Remote>>Agl:ManagerTabs (key / on)
  (foreach r (cdr (Agl:SuiteRead))
    (if (= "1" (car r)) (setq on (cons (strcase (nth 3 r)) on)))
  )
  (vl-remove-if-not '(lambda (tab) (or (= key (car tab)) (member (strcase (nth 3 tab)) on))) *agl:mgrtabs*)
)

;;;  The time of each step of the last opening of the Manager in this drawing (a tab shown,
;;;  another tab picked, Save...), for Agl-Diagnostics: *agl:mgrtimes* ((step . ms) ...), each
;;;  step its own time, without the steps timed inside it; *agl:mgrtotal* (tab ms), the whole
;;;  of it. Remote>>Agl:ManagerTimed applies f to args and adds its time to the step name,
;;;  while the Manager runs (*agl:mgrtiming*); out of it, it only applies f. A step is timed
;;;  where it is called, so the window of a tool shown out of the Manager times nothing:
(defun Remote>>Agl:ManagerTimed (name f args / in t0 dt r p)
  (if (not *agl:mgrtiming*)
    (apply f args)
    (progn
      (setq in             *agl:mgrinner*
            *agl:mgrinner* 0
            t0             (getvar "MILLISECS")
            r              (apply f args)
            dt             (- (getvar "MILLISECS") t0)
            p              (assoc name *agl:mgrtimes*)
            *agl:mgrtimes* (if p
                             (subst (cons name (+ (cdr p) (- dt *agl:mgrinner*))) p *agl:mgrtimes*)
                             (cons (cons name (- dt *agl:mgrinner*)) *agl:mgrtimes*)
                           )
            *agl:mgrinner* (+ in dt)
      )
      r
    )
  )
)

;;;  The window of the tool of tab (its App loaded first, once). Returns what to draw, nil
;;;  when the window was closed otherwise, or could not be shown:
(defun Remote>>Agl:ManagerShow (tab / f)
  (setq f (nth 4 tab))
  (if (not (eval f)) (Remote>>Agl:ManagerTimed (strcat (nth 1 tab) ": its App loaded") 'Agl:SuiteFileLoad (list (nth 3 tab))))
  (if (eval f)
    (apply f nil)
    (progn (princ (strcat "\n--> " (nth 1 tab) ": " (nth 3 tab) " could not be loaded.")) nil)
  )
)

;;;  The Manager on the tab key (nil: the tab shown last), then the window of each tab picked
;;;  until one is closed (OK, Cancel, Draw). What was drawn is drawn once it is closed.
;;;  The window is modeless (see the top of this file): this call shows it and returns nil,
;;;  and each button that needs the Lisp runs Remote>>Agl:ManagerEvent, which runs it again
;;;  on the tab of the window (*agl:mgrevent*):
(defun Remote>>Agl:Manager (key / *agl:wintabs* *agl:wintab* *agl:mgrtiming* tabs i tab res r t0)
  (setq *agl:mgrtiming* T
        *agl:mgrtimes*  nil
        *agl:mgrinner*  0
        t0              (getvar "MILLISECS")
  )
  (setq key  (cond (key) (*agl:mgrlast*))
        tabs (Remote>>Agl:ManagerTimed "Tabs of the Manager" 'Remote>>Agl:ManagerTabs (list key))
        i    (cond ((vl-position (assoc (cond (*agl:mgrevent*) (key)) tabs) tabs)) (0))
  )
  (while (and i (setq tab (nth i tabs)))
    (setq *agl:mgrlast* (car tab)
          *agl:wintabs* (list (nth 2 tab) (mapcar 'cadr tabs) i *agl:mgrtitle* *agl:mgrplace*
                              ;;  the event of its buttons: the Manager on the same tabs, this tab
                              (strcat "(Remote>>Agl:ManagerEvent \"" key "\" \"" (car tab) "\")")
                        )
          *agl:wintab*  nil
          res           (Remote>>Agl:ManagerShow tab)
          ;;  another tab picked (see Agl:WinShow), else the Manager is closed:
          i             *agl:wintab*
    )
  )
  (setq *agl:mgrtotal* (list (car tab) (- (getvar "MILLISECS") t0)))
  (cond
    ((not (and res tab (nth 5 tab))))
    ;;  Draw clicked in the modeless window: closed while drawing, then shown again on its tab
    ;;  (Escape ends the drawing, not the Manager):
    (*agl:mgrevent*
     (if Agl:WindowDone (Agl:WindowDone))
     (if (and (vl-catch-all-error-p (setq r (vl-catch-all-apply (nth 5 tab) (list res))))
              (not (wcmatch (strcase (vl-catch-all-error-message r)) "*CANCEL*,*QUIT*,*EXIT*"))
         )
       (princ (strcat "\n--> " (nth 1 tab) ": " (vl-catch-all-error-message r)))
     )
     (setq *agl:mgrevent* (car tab))
     (Remote>>Agl:Manager key)
    )
    ((apply (nth 5 tab) (list res)))
  )
  res
)

;;;  A button of the Manager that needs the Lisp, run at the command line (key: the tab the
;;;  Manager was opened on, tab: the tab of the window): the tool of the tab runs again and
;;;  gets the button from its window, as from a modal window. The window is closed when the
;;;  Lisp did not show it again (OK, Cancel, an error):
(defun Remote>>Agl:ManagerEvent (key tab / *agl:mgrevent* r)
  (setq *agl:mgrevent* tab
        r              (vl-catch-all-apply 'Remote>>Agl:Manager (list key))
  )
  (if Agl:WindowDone (Agl:WindowDone))
  (if (vl-catch-all-error-p r)
    (princ (strcat "\n--> " *agl:mgrtitle* ": " (vl-catch-all-error-message r)))
  )
  (princ)
)

;;;  The Manager on the tab key showing the preset id: the tab gets it once, as it is first
;;;  shown (*agl:mgrselect*, (key . id), see Remote>>Agl:ManagerSelect); shown again (a button,
;;;  another tab), it shows the preset it was on:
(defun Remote>>Agl:ManagerOn (key id)
  (setq *agl:mgrselect* (cons key id))
  (Remote>>Agl:Manager key)
)

;;;  The preset the tab key is asked to show (see Remote>>Agl:ManagerOn), nil: the one shown
;;;  last. Asked once:
(defun Remote>>Agl:ManagerSelect (key / id)
  (if (= key (car *agl:mgrselect*)) (setq id (cdr *agl:mgrselect*)))
  (setq *agl:mgrselect* nil)
  id
)

;;;  The tabs of the tools whose windows are in Remote (no App to load):
(defun Remote>>Agl:ManagerMaterials () (Remote>>Agl:MaterialDialog (Remote>>Agl:ManagerSelect "Materials")) nil)

;;;  The Hatch Presets tab, the preset selected in the Manager shown first.
(defun Remote>>Agl:ManagerHatchPresets () (Remote>>Agl:HatchPresetDialog (Remote>>Agl:ManagerSelect "HatchPresets")) nil)

(princ)
