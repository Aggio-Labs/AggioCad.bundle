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
;;;  what one run of Quick Draw draws one piece (the handle of its first object). A component
;;;  laid out in a Row or at the Ends of a line is placed by Agl:ComponentLaidRun; a Surface is
;;;  a preset of Quick Draw drawn with Pick, its method put over it by the catalogs:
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
       (if (member (car (nth 7 run)) '("Row" "Ends"))
         (Agl:ComponentLaidRun rec (nth 7 run))
         (Agl:QuickShapeRun rec)
       )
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

;;-------------------------=={ Layouts }==------------------------;;

;;  A component of Quick Shape whose Layout is Row or Ends (Catalog.Layouts of
;;  AggioCad.Core.dll) is placed along a line picked: two points, its pieces shown while the
;;  second one moves (grread, the object snaps of OSMODE and ORTHOMODE applied to the point
;;  clicked, a length typed then Enter along the line shown):
;;    Row    a piece at the start, then one each Spacing (else each length of the piece plus
;;           its Joint), as many as fit before the end
;;    Ends   a piece at each end, the second one turned back toward the first

;;;  A length of the catalogs in drawing units: a number with its unit ("16 in", "406 mm",
;;;  "0.4 m", "40 cm", "1.5 ft") converted, a number alone in drawing units; nil when it is
;;;  not one:
(defun Agl:ComponentLength (s / u v)
  (setq s (vl-string-trim " " (strcase (cond (s) ("")) T))
        u (cond
            ((wcmatch s "*mm") '(2 0.001))
            ((wcmatch s "*cm") '(2 0.01))
            ((wcmatch s "*in") '(2 0.0254))
            ((wcmatch s "*ft") '(2 0.3048))
            ((wcmatch s "*m") '(1 1.0))
          )
  )
  (if u
    (if (setq v (distof (vl-string-trim " " (substr s 1 (- (strlen s) (car u)))) 2))
      (/ (* v (cadr u)) (Remote>>Agl:MaterialUnitMetres))
    )
    (distof s)
  )
)

;;;  The extents of the shape *qs:tmp* at the scale scl, its insertion point at the origin and
;;;  no angle: (xmin ymin xmax ymax), nil when it has none:
(defun Agl:ComponentExtents (scl / sp ref mn mx r)
  (setq sp  (vla-get-ModelSpace (vla-get-ActiveDocument (vlax-get-acad-object)))
        ref (vla-InsertBlock sp (vlax-3d-point '(0.0 0.0 0.0)) *qs:tmp* scl scl scl 0.0)
        r   (vl-catch-all-apply 'vla-GetBoundingBox (list ref 'mn 'mx))
  )
  (vla-Delete ref)
  (if (not (vl-catch-all-error-p r))
    (progn
      (setq mn (vlax-safearray->list mn)
            mx (vlax-safearray->list mx)
      )
      (list (car mn) (cadr mn) (car mx) (cadr mx))
    )
  )
)

;;;  Where the pieces go between the points p1 and p2 (current UCS): ((point angle) ...), the
;;;  layout lay ("Row" or "Ends"), len the length of a piece, step the distance from one piece
;;;  to the next in a Row:
(defun Agl:ComponentSpots (p1 p2 lay len step / d a n i res)
  (setq d (distance p1 p2)
        a (if (equal d 0.0 1e-9) 0.0 (angle p1 p2))
  )
  (if (= "Ends" lay)
    (list (list p1 a) (list p2 (+ a pi)))
    (progn
      (setq n (if (or (< d len) (<= step 0.0)) 1 (1+ (fix (+ 1e-6 (/ (- d len) step)))))
            i 0
      )
      (repeat (min n 2000)
        (setq res (cons (list (polar p1 a (* i step)) a) res)
              i   (1+ i)
        )
      )
      (reverse res)
    )
  )
)

;;;  Show the pieces between p1 and p2 (their extents ext, see Agl:ComponentExtents) and the
;;;  line between the two points, over the drawing until the next redraw:
(defun Agl:ComponentShow (p1 p2 lay len step ext / l c)
  (setq l (list 4 p1 p2))
  (foreach sp (Agl:ComponentSpots p1 p2 lay len step)
    (setq c (mapcar '(lambda (xy) (polar (polar (car sp) (cadr sp) (car xy)) (+ (cadr sp) (/ pi 2)) (cadr xy)))
                    (list (list (nth 0 ext) (nth 1 ext))
                          (list (nth 2 ext) (nth 1 ext))
                          (list (nth 2 ext) (nth 3 ext))
                          (list (nth 0 ext) (nth 3 ext))
                    )
            )
          l (append l (list (nth 0 c) (nth 1 c) (nth 1 c) (nth 2 c) (nth 2 c) (nth 3 c) (nth 3 c) (nth 0 c)))
    )
  )
  (grvecs l)
)

;;;  The point p snapped by the running object snaps (OSMODE, none while F3 turned them off):
(defun Agl:ComponentSnap (p / m s r)
  (setq m (getvar "OSMODE"))
  (if (zerop (logand m 16384))
    (foreach x '((1 "_end") (2 "_mid") (4 "_cen") (8 "_nod") (16 "_qua") (32 "_int") (64 "_ins") (128 "_per") (256 "_tan") (512 "_nea"))
      (if (not (zerop (logand m (car x)))) (setq s (if s (strcat s "," (cadr x)) (cadr x))))
    )
  )
  (cond ((and s (setq r (osnap p s))) r) (p))
)

;;;  The point p from p1 kept horizontal or vertical while ORTHOMODE is on:
(defun Agl:ComponentOrtho (p1 p)
  (cond
    ((/= 1 (getvar "ORTHOMODE")) p)
    ((>= (abs (- (car p) (car p1))) (abs (- (cadr p) (cadr p1)))) (list (car p) (cadr p1) (caddr p1)))
    ((list (car p1) (cadr p) (caddr p1)))
  )
)

;;;  The second point of a line from p1, the pieces shown while it moves (Agl:ComponentShow):
;;;  clicked (snapped), or a length typed then Enter (along the line shown); nil on Enter
;;;  with nothing typed:
(defun Agl:ComponentEnd (p1 lay len step ext / g k v pt typed done res d)
  (princ (if (= "Ends" lay) "\nOther end (or type its length): " "\nEnd of the row (or type its length): "))
  (setq pt    p1
        typed ""
  )
  (while (not done)
    (setq g (grread T 15 0)
          k (car g)
          v (cadr g)
    )
    (cond
      ((= 5 k)
       (setq pt (Agl:ComponentOrtho p1 v))
       (redraw)
       (Agl:ComponentShow p1 pt lay len step ext)
      )
      ((= 3 k) (setq res (Agl:ComponentSnap (Agl:ComponentOrtho p1 v)) done T))
      ((or (= 25 k) (and (= 2 k) (member v '(13 32))))
       (if (and (/= "" typed) (setq d (distof typed)) (not (equal pt p1 1e-9)))
         (setq res (polar p1 (angle p1 pt) d))
       )
       (setq done T)
      )
      ((and (= 2 k) (= 8 v) (/= "" typed))
       (setq typed (substr typed 1 (1- (strlen typed))))
       (princ (chr 8))
       (princ " ")
       (princ (chr 8))
      )
      ((and (= 2 k) (< 31 v 127))
       (setq typed (strcat typed (chr v)))
       (princ (chr v))
      )
    )
  )
  (redraw)
  res
)

;;;  Place the shape of the preset rec, its material mat, along lines picked until Enter / Esc,
;;;  as its layout lay says ((layout (column . value) ...), see Agl:CatalogRun): each piece
;;;  exploded and hatched (Agl:QuickShapePiece), at the angle of its line:
(defun Agl:ComponentLaid (rec mat lay / *error* doc lyr scl ext len step sp p1 p2 n ref lk:ask lk:asked)

  ;;;  Escape or an error: what is shown cleared, the current layer given back, the shape
  ;;;  purged, the undo mark closed, the message said unless the user cancelled.
  (defun *error* (msg)
    (redraw)
    (if lyr (setvar "CLAYER" lyr))
    (Agl:QuickShapePurge)
    (vla-EndUndoMark doc)
    (if (not (wcmatch (strcase msg) "*BREAK*,*CANCEL*,*QUIT*,*EXIT*"))
      (princ (strcat "\nError: " msg))
    )
    (princ)
  )
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (vla-StartUndoMark doc)
  (cond
    ((not (Agl:QuickShapeDefine (nth 4 rec)))
     (princ (strcat "\nThe shape " (nth 4 rec) " of the preset \"" (nth 2 rec) "\" was not found."))
    )
    ((not (setq scl (cond ((distof (nth 5 rec))) (1.0))
                ext (Agl:ComponentExtents scl)
          )
     )
     (princ (strcat "\nThe shape " (nth 4 rec) " is empty."))
    )
    (T
     (setq lk:ask T)
     (foreach k (list (nth 7 mat) (nth 8 mat)) (if (and k (/= "" k)) (Remote>>Agl:LayerKeyLayer k)))
     (setq len  (- (nth 2 ext) (nth 0 ext))
           step (cond
                  ((Agl:ComponentLength (cdr (assoc "Spacing" (cdr lay)))))
                  ((+ len (cond ((Agl:ComponentLength (cdr (assoc "Joint" (cdr lay))))) (0.0))))
                )
           sp   (if (= 1 (getvar "CVPORT")) (vla-get-PaperSpace doc) (vla-get-ModelSpace doc))
           n    0
           lyr  (getvar "CLAYER")
     )
     (vl-catch-all-apply 'setvar (list "CLAYER" (Remote>>Agl:LayerKeyLayer (nth 7 mat))))
     (princ (strcat "\n" (nth 2 rec) (if (= "Ends" (car lay)) ", at each end" ", in a row") " (Enter or Esc to stop):"))
     (while (and (setq p1 (getpoint (if (= "Ends" (car lay)) "\nFirst end: " "\nStart of the row: ")))
                 (setq p2 (Agl:ComponentEnd p1 (car lay) len step ext))
            )
       (foreach x (Agl:ComponentSpots p1 p2 (car lay) len step)
         (setq ref (vla-InsertBlock sp
                                    (vlax-3d-point (trans (car x) 1 0))
                                    *qs:tmp*
                                    scl
                                    scl
                                    scl
                                    (angle '(0.0 0.0 0.0) (trans (polar '(0.0 0.0 0.0) (cadr x) 1.0) 1 0 T))
                   )
         )
         (Agl:QuickShapePiece (vlax-vla-object->ename ref) mat)
         (setq n (1+ n))
       )
     )
     (setvar "CLAYER" lyr)
     (setq lyr nil)
     (princ (strcat "\n" (itoa n) " piece(s) placed."))
    )
  )
  (Agl:QuickShapePurge)
  (vla-EndUndoMark doc)
  (princ)
)

;;;  Draw the preset rec of Quick Shape laid out as lay says (Agl:ComponentLaid), with its
;;;  material and the data of Quick Shape, as Agl:QuickShapeRun draws it:
(defun Agl:ComponentLaidRun (rec lay / mat mt:tag)
  (if (setq mat (Remote>>Agl:MaterialGetAs (nth 3 rec) (nth *qs:view* rec)))
    (progn
      (Agl:QuickShapeRecentAdd (car rec))
      (setq mt:tag (list (cons "Tool" "QuickShape") (cons "Preset" (car rec))))
      (Agl:ComponentLaid rec (Agl:QuickShapeMat mat rec) lay)
    )
    (princ (strcat "\nThe material of the preset \"" (nth 2 rec) "\" no longer exists (" (nth 3 rec) ")."))
  )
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
