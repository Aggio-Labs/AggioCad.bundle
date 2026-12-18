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
;;  is run by the palette itself. A component drawn keeps its id, its size and its piece in its
;;  AggioCad data (Component, Size, Piece): the Properties palette shows them
;;  (AggioCad.Properties.dll, Installer\Properties\Component.cs) and draws a piece of Quick Shape
;;  again at the size picked there (Agl:ComponentSize).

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

;;;  The objects made after the entity mark (nil: every object of the drawing), but the
;;;  attributes and vertices of a block or a polyline:
(defun Agl:ToolPaletteMade (mark / res)
  (while (setq mark (if mark (entnext mark) (entnext)))
    (if (not (member (cdr (assoc 0 (entget mark))) '("ATTRIB" "VERTEX" "SEQEND")))
      (setq res (cons mark res))
    )
  )
  (reverse res)
)

;;;  Draw the tool id of the catalogs (sent by the palette when its tile is clicked), at the size
;;;  named size (nil: the size of its tile). A component: what it draws carries its id and its
;;;  size (qs:tags, see Agl:QuickShapePiece); each shape of Quick Shape is a piece of its own,
;;;  what one run of Quick Draw draws one piece (the handle of its first object):
(defun Agl:ToolRun (id size / run rec mark made qs:tags)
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
     (if (nth 6 run) (setq qs:tags (list (cons "Component" (nth 6 run)) (cons "Size" (nth 5 run)))))
     (if (= "QuickShape" (cadr run))
       (Agl:QuickShapeRun rec)
       (progn
         (setq mark (entlast))
         (Agl:QuickDrawRun rec)
         (if (and qs:tags (setq made (Agl:ToolPaletteMade mark)))
           (foreach e made
             (Remote>>Agl:MaterialTagPut e (append qs:tags (list (cons "Piece" (cdr (assoc 5 (entget (car made))))))))
           )
         )
       )
     )
    )
  )
  (princ)
)

;;-------------------------=={ Sizes }==------------------------;;

;;;  Where the piece of the entity e is now: (point direction), its world point and direction
;;;  (the data of *qs:pieceapp* of Quick Shape, see Agl:QuickShapePiece), nil when it has none:
(defun Agl:ComponentPlace (e / app d)
  (setq app (cond (*qs:pieceapp*) ("AGGIOCAD_PIECE")))
  (if (setq d (cdr (assoc app (cdr (assoc -3 (entget e (list app)))))))
    (if (and (assoc 1011 d) (assoc 1013 d)) (list (cdr (assoc 1011 d)) (cdr (assoc 1013 d))))
  )
)

;;;  The objects of the drawing that make the piece of the entity e: its Piece, at its point
;;;  (a copy of a piece has the same Piece, at another point):
(defun Agl:ComponentPieceEnts (e / p at ss i x res)
  (setq p  (Remote>>Agl:MaterialTag e "Piece")
        at (car (Agl:ComponentPlace e))
  )
  (if (and p at (setq ss (ssget "_X" (list (list -3 (list (cond (*qs:pieceapp*) ("AGGIOCAD_PIECE"))))))))
    (repeat (setq i (sslength ss))
      (setq x (ssname ss (setq i (1- i))))
      (if (and (= p (Remote>>Agl:MaterialTag x "Piece")) (equal at (car (Agl:ComponentPlace x)) 1e-6))
        (setq res (cons x res))
      )
    )
  )
  res
)

;;;  T when one of the entities ents is on a locked layer:
(defun Agl:ComponentLocked-p (ents)
  (vl-some '(lambda (x) (= 4 (logand 4 (cdr (assoc 70 (tblsearch "LAYER" (cdr (assoc 8 (entget x))))))))) ents)
)

;;;  Draw the piece of the entity e again at the size named size of its component: the shape
;;;  of that size inserted at the point and the angle of the piece now (Agl:ComponentPlace), in
;;;  the space of e, exploded and hatched as Quick Shape does (Agl:QuickShapePiece), the objects
;;;  of the piece erased.
;;;  Only a component of Quick Shape: a band of Quick Draw has no point to be drawn at again.
;;;  Returns the objects made, nil when it said why it could not:
(defun Agl:ComponentPieceSize (e size / comp run rec mat pl old obj sp ref scl qs:tags mt:tag lk:ask)
  (setq comp (Remote>>Agl:MaterialTag e "Component")
        run  (Agl:CatalogRun *agl:contents comp size)
  )
  (cond
    ((not run) (princ (strcat "\nThe component " comp " is not in the catalogs.")) nil)
    ((/= "QuickShape" (cadr run))
     (princ (strcat "\n" (nth 4 run) ": a component of " (cadr run) " cannot change its size yet, draw it again."))
     nil
    )
    ((not (Agl:ToolPaletteNeeds "QuickShape" T)) nil)
    ((not (setq rec (Agl:ToolPaletteRec run)))
     (princ (strcat "\n" (nth 4 run) ": the preset " (caddr run) " no longer exists."))
     nil
    )
    ((not (setq mat (Remote>>Agl:MaterialGetAs (nth 3 rec) (nth *qs:view* rec))))
     (princ (strcat "\n" (nth 4 run) ": the material " (nth 3 rec) " no longer exists."))
     nil
    )
    ((not (setq pl (Agl:ComponentPlace e)))
     (princ (strcat "\n" (nth 4 run) ": this piece does not say where it was drawn, draw it again."))
     nil
    )
    ((Agl:ComponentLocked-p (setq old (Agl:ComponentPieceEnts e)))
     (princ (strcat "\n" (nth 4 run) ": the piece is on a locked layer."))
     nil
    )
    ((not (Agl:QuickShapeDefine (nth 4 rec)))
     (princ (strcat "\n" (nth 4 run) ": the shape " (nth 4 rec) " was not found."))
     nil
    )
    (T
     (setq mat     (Agl:QuickShapeMat mat rec)
           scl     (cond ((distof (nth 5 rec))) (1.0))
           obj     (vlax-ename->vla-object e)
           sp      (vla-ObjectIDToObject (vla-get-Document obj) (vla-get-OwnerID obj))
           ref     (vla-InsertBlock sp
                                    (vlax-3d-point (car pl))
                                    *qs:tmp*
                                    scl
                                    scl
                                    scl
                                    (angle '(0.0 0.0) (cadr pl))
                   )
           qs:tags (list (cons "Component" (nth 6 run)) (cons "Size" (nth 5 run)))
           mt:tag  (list (cons "Tool" "QuickShape") (cons "Preset" (car rec)))
     )
     (vl-catch-all-apply 'vla-put-Layer (list ref (Remote>>Agl:LayerKeyLayer (nth 7 mat))))
     (foreach x old (entdel x))
     (setq ref (Agl:QuickShapePiece (vlax-vla-object->ename ref) mat))
     (Agl:QuickShapePurge)
     ref
    )
  )
)

;;;  Draw the pieces of the components of the entities of handles again at the size named size
;;;  (sent by the Properties palette when a size is picked there, Installer\Properties\Component.cs),
;;;  each piece once (its Piece and its point: a copy is a piece of its own), in one undo; the
;;;  objects made selected, so the palette shows them:
(defun Agl:ComponentSize (handles size / doc e p done made ss)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (vla-StartUndoMark doc)
  (foreach h handles
    (if (and (setq e (handent h))
             (entget e)
             (Remote>>Agl:MaterialTag e "Component")
             (setq p (list (Remote>>Agl:MaterialTag e "Piece") (car (Agl:ComponentPlace e))))
             (car p)
             (not (vl-member-if '(lambda (x) (and (= (car x) (car p)) (equal (cadr x) (cadr p) 1e-6))) done))
        )
      (setq done (cons p done)
            made (append made (Agl:ComponentPieceSize e size))
      )
    )
  )
  (vla-EndUndoMark doc)
  (if made
    (progn
      (setq ss (ssadd))
      (foreach x made (if (entget x) (ssadd x ss)))
      (sssetfirst nil ss)
      (princ (strcat "\n" (itoa (length done)) " piece(s), size " size "."))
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
