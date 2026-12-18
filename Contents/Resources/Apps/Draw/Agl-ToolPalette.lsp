;; Tool Palette - Draw the tools of the catalogs from a palette docked beside the drawing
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

;;-------------------------=={ Tool Palette }==------------------------;;

;;  The tool palette of AggioCad (Agl-ToolPalette), made to replace the Tool Palettes of
;;  AutoCAD Architecture: a palette set of AutoCAD, docked or floating, shown by
;;  AggioCad.Windows.dll (Agl:ToolPalette, Installer\Windows\ToolPalette.cs), that shows the
;;  tools of the catalogs (Res\Catalogs, read by AggioCad.Core.dll: Agl:CatalogTools,
;;  Agl:CatalogRun; see Conventions\Catalogs.md). The palette reads the catalogs itself; the
;;  Lisp gives it the preview of each tool (Agl:ToolPaletteSpecs) and draws the tool clicked
;;  (Agl:ToolRun, sent by the palette): a component is a preset of Quick Draw or Quick Shape
;;  with the values of a size put over it, a preset tool the preset as it is; a command tool
;;  is run by the palette itself.

;;  The Apps files of Quick Draw and Quick Shape, whose presets the tools draw:
(setq *tlp:quickdraw*  "AggioCad\\Apps\\Draw\\Agl-QuickDraw.lsp"
      *tlp:quickshape* "AggioCad\\Apps\\Draw\\Agl-QuickShape.lsp"
)

;;;  T once the functions of the drawing tool method ("QuickDraw" or "QuickShape") are
;;;  defined: turned on in the Startup Suite (asked to turn it on when it is off, when ask; never
;;;  loaded without asking), then loaded when its functions are not defined yet:
(defun Agl:ToolPaletteNeeds (method ask / pth fn name)
  (if (= "QuickShape" method)
    (setq pth  *tlp:quickshape*
          fn   'Agl:QuickShapeRun
          name "Quick Shape (Agl-QuickShape)"
    )
    (setq pth  *tlp:quickdraw*
          fn   'Agl:QuickDrawGallerySpec
          name "Quick Draw (Agl-QuickDraw)"
    )
  )
  (cond
    ((eval fn) T)
    ((not (or (Agl:SuiteFileOn-p pth)
              (and ask
                   (Agl:SuiteAsk (list (strcat name " is turned off in the Startup Suite.")
                                       "The tool palette draws its presets: turn it on and load it?"
                                 )
                                 "Yes"
                                 "No"
                   )
                   (Agl:SuiteFileOn pth)
              )
          )
     )
     (if ask (princ (strcat "\nThe tool palette needs " name ", turned off in the Startup Suite (Agl-Suite).")))
     nil
    )
    ((and (Agl:SuiteFileLoad pth) (eval fn)) T)
    (T (princ (strcat "\nThe tool palette: " pth " could not be loaded.")) nil)
  )
)

;;;  The preset run draws ((kind method preset ((index value) ...) name size), see
;;;  Agl:CatalogRun): the row of its preset read by its drawing tool, each value of the size
;;;  put at its index; nil when the preset no longer exists:
(defun Agl:ToolPaletteRec (run / u rec)
  (setq u (strcase (caddr run)))
  (foreach r (if (= "QuickShape" (cadr run)) (Agl:QuickShapeRead) (Agl:QuickDrawRead))
    (if (and (not rec) (= u (strcase (car r)))) (setq rec r))
  )
  (if rec
    (foreach x (cadddr run)
      (if (< (car x) (length rec)) (setq rec (Remote>>Agl:ListSubst rec (car x) (cadr x))))
    )
  )
  rec
)

;;;  The preview of the tool run, as the Gallery shows its preset (see Agl:QuickDrawGallerySpecs):
;;;  views the materials joined to their Cut and Surface (Remote>>Agl:MaterialReadViews); "" for
;;;  a tool that draws no preset, or whose drawing tool is turned off:
(defun Agl:ToolPaletteSpec (run views / rec mat qs)
  (setq qs (= "QuickShape" (cadr run)))
  (cond
    ((not (member (car run) '("component" "preset"))) "")
    ((not (Agl:ToolPaletteNeeds (cadr run) nil)) "")
    ((not (setq rec (Agl:ToolPaletteRec run))) "")
    ((not (setq mat (assoc (nth 3 rec)
                           (if (= "Surface" (nth (if qs *qs:view* *qd:view*) rec)) (cadr views) (car views))
                    )
          )
     )
     ""
    )
    (qs
     (strcat "O*"
             (Agl:QuickShapeGeomSpec (nth 4 rec))
             (Remote>>Agl:MaterialBand "P" (Agl:QuickShapeMat mat rec) 1.0)
     )
    )
    ((Agl:QuickDrawGallerySpec (cons rec (Agl:QuickDrawMat mat rec))))
  )
)

;;;  The previews of the tools of the palettes: (id spec id spec ...), made at the scale of the
;;;  drawing (2 in a drawing at 1:1, see Agl:QuickDrawGallerySpecs):
(defun Agl:ToolPaletteSpecs (/ views ds res run)
  (setq views (Remote>>Agl:MaterialReadViews)
        ds    (Remote>>Agl:MaterialDrawScale)
  )
  ((lambda (*mt:drawscaleat*)
     (foreach id (Agl:CatalogTools *agl:contents)
       (setq run (Agl:CatalogRun *agl:contents id)
             res (cons (if run (Agl:ToolPaletteSpec run views) "") (cons id res))
       )
     )
   )
    (if (equal ds 1.0 1e-9) 2.0 ds)
  )
  (reverse res)
)

;;;  Draw the tool id of the catalogs (sent by the palette when its tile is clicked), at the size
;;;  named size (nil: the size of its tile):
(defun Agl:ToolRun (id size / run rec)
  (setq run (if Agl:CatalogRun (Agl:CatalogRun *agl:contents id size)))
  (cond
    ((not run) (princ (strcat "\nThe tool " id " is not in the catalogs.")))
    ((= "command" (car run)) (vla-SendCommand (vla-get-ActiveDocument (vlax-get-acad-object)) (strcat (cadr run) " ")))
    ((not (member (car run) '("component" "preset")))
     (princ (strcat "\nThe tool " (nth 4 run) " (" (car run) ") cannot be drawn yet."))
    )
    ((not (Agl:ToolPaletteNeeds (cadr run) T)))
    ((not (setq rec (Agl:ToolPaletteRec run)))
     (princ (strcat "\nThe tool " (nth 4 run) ": the preset " (caddr run) " no longer exists."))
    )
    (T
     (princ (strcat "\n" (nth 4 run) (if (/= "" (nth 5 run)) (strcat " " (nth 5 run)) "")))
     (if (= "QuickShape" (cadr run)) (Agl:QuickShapeRun rec) (Agl:QuickDrawRun rec))
    )
  )
  (princ)
)

;;-------------------------=={ Commands }==------------------------;;

;;; Tool Palette
;;; Shows the tool palette, docked beside the drawing: the tools of the catalogs, each drawn
;;; by a click.
(defun c:Agl-ToolPalette (/ bad)
  (cond
    ((not (and Agl:ToolPalette Agl:CatalogRun))
     (princ "\nThe tool palette needs AggioCad.Windows.dll and AggioCad.Core.dll, not loaded.")
    )
    (T
     ;;  Quick Draw gives the previews of most tools (Quick Shape only when it is turned on):
     (Agl:ToolPaletteNeeds "QuickDraw" T)
     (Agl:ToolPaletteNeeds "QuickShape" nil)
     (apply 'Agl:ToolPalette (cons *agl:contents (Agl:ToolPaletteSpecs)))
     (if (setq bad (Agl:CatalogProblems *agl:contents))
       (progn
         (princ (strcat "\nThe catalogs have " (itoa (length bad)) " problem(s):"))
         (foreach x bad (princ (strcat "\n  " x)))
       )
     )
    )
  )
  (princ)
)

(princ)
