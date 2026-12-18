;; QuickShape - Insert premade shapes from DWG libraries and fill them with a material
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

;;-------------------------=={ Shape libraries }==------------------------;;

;;  The shapes are the blocks of the library drawings: every .dwg of the Res\Shapes folder
;;  is a library, every block in it is a shape (layouts, xrefs and anonymous blocks
;;  excepted). A shape is named "<Library>|<Block>" (e.g. "Shapes|Stud-2x4"). The block base
;;  point is the insertion point, its units (Block Units) scale it to the drawing units.
;;  The libraries are read with ObjectDBX (not opened), or from the drawing itself when it
;;  is open in AutoCAD.
;;  *qs:folder* is the default folder of the libraries; they are read from its user copy once
;;  a shape was added (User\Modules\Dynalisp\Res\Shapes, see Agl:QuickShapeDir):
(setq *qs:folder* (strcat *agl:res "\\Shapes")
      *qs:tmp*    "DynalispQuickShape"
)

;;  Shapes of the starter library Shapes.dwg, made when the Shapes folder has no library:
;;  (block (x y x y ...) ...), closed polylines in inches, base point at 0,0. An outline
;;  inside another one is an island (the hatch fills the space between them):
(setq *qs:starter*
  '(("Stud-2x4" (0. 0. 3.5 0. 3.5 1.5 0. 1.5))
    ("Stud-2x6" (0. 0. 5.5 0. 5.5 1.5 0. 1.5))
    ("Stud-2x8" (0. 0. 7.25 0. 7.25 1.5 0. 1.5))
    ("Brick-Modular" (0. 0. 3.625 0. 3.625 2.25 0. 2.25))
    ("CMU-8"
     (0. 0. 15.625 0. 15.625 7.625 0. 7.625)
     (1. 1.25 7.3125 1.25 7.3125 6.375 1. 6.375)
     (8.3125 1.25 14.625 1.25 14.625 6.375 8.3125 6.375)
    )
    ("HSS-4x4-0.25" (0. 0. 4. 0. 4. 4. 0. 4.) (0.25 0.25 3.75 0.25 3.75 3.75 0.25 3.75))
   )
)

;;;  Item nam of a collection, nil when missing:
(defun Agl:QuickShapeItem (coll nam / x)
  (if (not (vl-catch-all-error-p (setq x (vl-catch-all-apply 'vla-item (list coll nam))))) x)
)

;;;  Database of the drawing path: (document nil) when it is open in AutoCAD, else
;;;  (ObjectDBX-document T) to release once used (nil if it cannot be read). Without path:
;;;  a new empty ObjectDBX document:
(defun Agl:QuickShapeDb (path / acad doc)
  (setq acad (vlax-get-acad-object))
  (if path
    (vlax-for d (vla-get-Documents acad)
      (if (= (strcase (vla-get-FullName d)) (strcase path)) (setq doc d))
    )
  )
  (cond
    (doc (list doc nil))
    ((vl-catch-all-error-p
       (setq doc (vl-catch-all-apply 'vla-GetInterfaceObject
                                     (list acad (strcat "ObjectDBX.AxDbDocument." (itoa (atoi (getvar "ACADVER")))))
                 )
       )
     )
     nil
    )
    ((and path (vl-catch-all-error-p (vl-catch-all-apply 'vla-Open (list doc path))))
     (vlax-release-object doc)
     nil
    )
    ((list doc t))
  )
)

;;;  Release a database of Agl:QuickShapeDb:
(defun Agl:QuickShapeRelease (db)
  (if (cadr db) (vlax-release-object (car db)))
)

;;;  Folder of the libraries to read: the user copy when there is one, else the default
;;;  folder (see Agl:UserDir in AggioCad.mnl):
(defun Agl:QuickShapeDir () (Agl:UserDir *qs:folder*))

;;;  Folder where the libraries are saved: the user copy, made from the default libraries
;;;  the first time:
(defun Agl:QuickShapeDirW () (Agl:UserDirW *qs:folder*))

;;;  Make the starter library Shapes.dwg (see *qs:starter*):
(defun Agl:QuickShapeStarter (/ db blk dir)
  (setq dir (Agl:QuickShapeDirW))
  (if (setq db (Agl:QuickShapeDb nil))
    (progn
      (foreach s *qs:starter*
        (setq blk (vla-Add (vla-get-Blocks (car db)) (vlax-3d-point '(0. 0. 0.)) (car s)))
        (vla-put-Units blk 1) ; inches
        (foreach pts (cdr s) (vla-put-Closed (vlax-invoke blk 'AddLightWeightPolyline pts) :vlax-true))
      )
      (vl-catch-all-apply 'vla-SaveAs (list (car db) (strcat dir "\\Shapes.dwg")))
      (Agl:QuickShapeRelease db)
    )
  )
)

;;;  Library drawings (full paths). The starter library is made when there is none:
(defun Agl:QuickShapeLibs (/ lst)
  (if (not (setq lst (vl-directory-files (Agl:QuickShapeDir) "*.dwg" 1)))
    (progn
      (Agl:QuickShapeStarter)
      (setq lst (vl-directory-files (Agl:QuickShapeDir) "*.dwg" 1))
    )
  )
  (mapcar '(lambda (f) (strcat (Agl:QuickShapeDir) "\\" f)) (acad_strlsort lst))
)

;;;  Blocks of the library path, sorted. The blocks of a library read with ObjectDBX are kept
;;;  in *qs:cache* until the file changes, so the libraries are only read again when edited:
(defun Agl:QuickShapeBlocks (path / time hit db lst)
  (setq time (vl-file-systime path)
        hit  (assoc (strcase path) *qs:cache*)
  )
  (if (and hit (equal time (cadr hit)))
    (caddr hit)
    (progn
      (if (setq db (Agl:QuickShapeDb path))
        (progn
          (vlax-for b (vla-get-Blocks (car db))
            (if
              (and (= :vlax-false (vla-get-IsLayout b))
                   (= :vlax-false (vla-get-IsXRef b))
                   (not (wcmatch (vla-get-Name b) "`**"))
              )
              (setq lst (cons (vla-get-Name b) lst))
            )
          )
          (setq lst (acad_strlsort lst))
          ;;  A library open in AutoCAD can change without being saved: it is not cached:
          (if (cadr db)
            (setq *qs:cache* (cons (list (strcase path) time lst) (vl-remove hit *qs:cache*)))
          )
          (Agl:QuickShapeRelease db)
        )
      )
      lst
    )
  )
)

;;;  The points of the segment p -> q of a polyline (2D), its end left out: p alone when it is
;;;  straight, else 8 points of its arc of bulge b (the tangent of a quarter of its angle):
(defun Agl:QuickShapeArcPts (p q b / th r c a0 k res)
  (if (< (abs b) 1e-9)
    (list p)
    (progn
      (setq th (* 4.0 (atan b))
            r  (/ (distance p q) (* 2.0 (sin (/ th 2.0))))
            c  (polar p (+ (angle p q) (/ pi 2.0) (/ th -2.0)) r)
            a0 (angle c p)
            k  0
      )
      (repeat 8
        (setq res (cons (polar c (+ a0 (* th (/ k 8.0))) (abs r)) res)
              k   (1+ k)
        )
      )
      (reverse res)
    )
  )
)

;;;  The closed outline of the object o of a block (a polyline, a circle, an ellipse or a
;;;  spline that is closed) as a list of 2D points, for the preview of its shape; nil for
;;;  another object (a line, an open polyline: linework, not hatched):
(defun Agl:QuickShapeLoop (o / typ c n i res cen rad s e)
  (setq typ (vla-get-ObjectName o))
  (cond
    ((= "AcDbPolyline" typ)
     (setq c (vlax-get o 'Coordinates)
           n (/ (length c) 2)
           i 0
     )
     (if (and (< 2 n)
              (or (= :vlax-true (vla-get-Closed o))
                  (equal (list (car c) (cadr c)) (list (nth (- (length c) 2) c) (last c)) 1e-9)
              )
         )
       (progn
         (repeat n
           (setq res (append res
                             (Agl:QuickShapeArcPts
                               (list (nth (* 2 i) c) (nth (1+ (* 2 i)) c))
                               (list (nth (* 2 (rem (1+ i) n)) c) (nth (1+ (* 2 (rem (1+ i) n))) c))
                               (vla-GetBulge o i)
                             )
                     )
                 i   (1+ i)
           )
         )
         res
       )
     )
    )
    ((= "AcDbCircle" typ)
     (setq cen (vlax-get o 'Center)
           rad (vla-get-Radius o)
           i   0
     )
     (repeat 32
       (setq res (cons (polar (list (car cen) (cadr cen)) (* i (/ pi 16.0)) rad) res)
             i   (1+ i)
       )
     )
     (reverse res)
    )
    ;;  A closed ellipse or spline: 32 points along it (nil when it cannot be read):
    ((wcmatch typ "AcDbEllipse,AcDbSpline")
     (if (and (not (vl-catch-all-error-p (setq s (vl-catch-all-apply 'vlax-curve-getStartParam (list o)))))
              (not (vl-catch-all-error-p (setq e (vl-catch-all-apply 'vlax-curve-getEndParam (list o)))))
              (vlax-curve-isClosed o)
         )
       (progn
         (setq i 0)
         (repeat 32
           (if (setq c (vlax-curve-getPointAtParam o (+ s (* (- e s) (/ i 32.0)))))
             (setq res (cons (list (car c) (cadr c)) res))
           )
           (setq i (1+ i))
         )
         (reverse res)
       )
     )
    )
  )
)

;;;  The closed outlines of the blocks of the library path, for the previews of the Gallery:
;;;  ((BLOCK loop ...) ...), a loop a list of 2D points of the block (see Agl:QuickShapeLoop).
;;;  Kept in *qs:outlines* until the file changes, as the blocks in *qs:cache* (a library open
;;;  in AutoCAD is read each time):
(defun Agl:QuickShapeLibOutlines (path / time hit db lst loops l)
  (setq time (vl-file-systime path)
        hit  (assoc (strcase path) *qs:outlines*)
  )
  (if (and hit (equal time (cadr hit)))
    (caddr hit)
    (progn
      (if (setq db (Agl:QuickShapeDb path))
        (progn
          (vlax-for b (vla-get-Blocks (car db))
            (if
              (and (= :vlax-false (vla-get-IsLayout b))
                   (= :vlax-false (vla-get-IsXRef b))
                   (not (wcmatch (vla-get-Name b) "`**"))
              )
              (progn
                (setq loops nil)
                (vlax-for o b
                  (if (and (not (vl-catch-all-error-p (setq l (vl-catch-all-apply 'Agl:QuickShapeLoop (list o))))) l)
                    (setq loops (cons l loops))
                  )
                )
                (if loops (setq lst (cons (cons (strcase (vla-get-Name b)) (reverse loops)) lst)))
              )
            )
          )
          (if (cadr db)
            (setq *qs:outlines* (cons (list (strcase path) time lst) (vl-remove hit *qs:outlines*)))
          )
          (Agl:QuickShapeRelease db)
        )
      )
      lst
    )
  )
)

;;;  The closed outlines of the shape ref ("<Library>|<Block>") as the part of the spec of a
;;;  tile that draws them (G, see Installer\Windows\Engine\Hatch.cs: its points x,y divided
;;;  by spaces, its loops by ";", then "*"), "" when it has none (the tile then shows the hatch
;;;  alone):
(defun Agl:QuickShapeGeomSpec (ref / sp loops)
  (setq sp    (Agl:QuickShapeSplit ref)
        loops (cdr (assoc (strcase (cadr sp)) (Agl:QuickShapeLibOutlines (car sp))))
  )
  (if loops
    (strcat "G?"
            (Agl:LM:lst->str
              (mapcar '(lambda (l)
                         (Agl:LM:lst->str (mapcar '(lambda (p) (strcat (rtos (car p) 2 6) "," (rtos (cadr p) 2 6))) l) " ")
                       )
                      loops
              )
              ";"
            )
            "*"
    )
    ""
  )
)

;;;  Every shape of the libraries: ("<Library>|<Block>" ...):
(defun Agl:QuickShapeList (/ lst)
  (foreach lib (Agl:QuickShapeLibs)
    (foreach b (Agl:QuickShapeBlocks lib)
      (setq lst (cons (strcat (vl-filename-base lib) "|" b) lst))
    )
  )
  (reverse lst)
)

;;;  Shape "<Library>|<Block>" -> (library-path block):
(defun Agl:QuickShapeSplit (ref / i)
  (if (setq i (vl-string-search "|" ref))
    (list (strcat (Agl:QuickShapeDir) "\\" (substr ref 1 i) ".dwg") (substr ref (+ 2 i)))
    (list (strcat (Agl:QuickShapeDir) "\\Shapes.dwg") ref)
  )
)

;;;  Delete the temporary block of the shape from the current drawing (when it is not used):
(defun Agl:QuickShapePurge (/ blk)
  (if (setq blk (Agl:QuickShapeItem (vla-get-Blocks (vla-get-ActiveDocument (vlax-get-acad-object))) *qs:tmp*))
    (vl-catch-all-apply 'vla-Delete (list blk))
  )
)

;;;  Copy the shape ref into the current drawing as the temporary block *qs:tmp* (its
;;;  definition is renamed in an empty ObjectDBX document on the way, so the library is never
;;;  changed and a block of the drawing with the same name is never used). Returns T on success:
(defun Agl:QuickShapeDefine (ref / pr src tmp def ok)
  (setq pr (Agl:QuickShapeSplit ref))
  (Agl:QuickShapePurge)
  (if (and (findfile (car pr)) (setq src (Agl:QuickShapeDb (car pr))))
    (progn
      (if
        (and (setq def (Agl:QuickShapeItem (vla-get-Blocks (car src)) (cadr pr)))
             (setq tmp (Agl:QuickShapeDb nil))
        )
        (progn
          (vlax-invoke (car src) 'CopyObjects (list def) (vla-get-Blocks (car tmp)))
          (vla-put-Name (vla-item (vla-get-Blocks (car tmp)) (cadr pr)) *qs:tmp*)
          (vlax-invoke (car tmp)
                       'CopyObjects
                       (list (vla-item (vla-get-Blocks (car tmp)) *qs:tmp*))
                       (vla-get-Blocks (vla-get-ActiveDocument (vlax-get-acad-object)))
          )
          (Agl:QuickShapeRelease tmp)
          (setq ok t)
        )
      )
      (Agl:QuickShapeRelease src)
    )
  )
  ok
)

;;;  Ask the name of a new shape: a valid block name (Enter: nil):
(defun Agl:QuickShapeAskName (/ nam)
  (while
    (and (/= "" (setq nam (vl-string-trim " " (getstring t "\nName of the shape <cancel>: "))))
         (not (snvalid nam))
    )
    (princ "\nInvalid block name (no < > / \\ \" : ; ? * | , = `).")
  )
  (if (/= "" nam) nam)
)

;;;  Add the objects selected as a new shape (block) of the library path, with a base point and a
;;;  name asked on the command line. A shape of the same name is replaced after confirmation.
;;;  The library is saved (with ObjectDBX, or as an open drawing) in the user copy of the
;;;  libraries folder, made the first time. Returns the new shape ref:
(defun Agl:QuickShapeAdd (path / ss bp nam db blk objs old i res)
  (setq path (strcat (Agl:QuickShapeDirW) "\\" (vl-filename-base path) ".dwg"))
  (princ (strcat "\nAdd a shape to " (vl-filename-base path) ".dwg - select its objects:"))
  (cond
    ((not (setq ss (ssget))))
    ((not (setq bp (getpoint "\nBase point of the shape (insertion point): "))))
    ((not (setq nam (Agl:QuickShapeAskName))))
    ((not (setq db (Agl:QuickShapeDb path)))
     (alert (strcat "\nError: the library could not be opened:\n" path))
    )
    ((and (setq blk (Agl:QuickShapeItem (vla-get-Blocks (car db)) nam))
          (progn
            (initget "Yes No")
            (/= "Yes" (getkword (strcat "\nThe shape " nam " exists. Replace it? [Yes/No] <No>: ")))
          )
     )
     (Agl:QuickShapeRelease db)
    )
    (t
     (if blk
       (progn
         (vlax-for e blk (setq old (cons e old)))
         (foreach e old (vla-Delete e))
       )
       (setq blk (vla-Add (vla-get-Blocks (car db)) (vlax-3d-point (trans bp 1 0)) nam))
     )
     (vla-put-Origin blk (vlax-3d-point (trans bp 1 0)))
     (vla-put-Units blk (getvar "INSUNITS"))
     (repeat (setq i (sslength ss)) (setq objs (cons (vlax-ename->vla-object (ssname ss (setq i (1- i)))) objs)))
     (vlax-invoke (vla-get-ActiveDocument (vlax-get-acad-object)) 'CopyObjects objs blk)
     (if
       (vl-catch-all-error-p
         (vl-catch-all-apply (if (cadr db) 'vla-SaveAs 'vla-Save) (if (cadr db) (list (car db) path) (list (car db))))
       )
       (alert (strcat "\nError: the library could not be saved:\n" path "\n(is it open by someone else?)"))
       (setq res (strcat (vl-filename-base path) "|" nam))
     )
     (Agl:QuickShapeRelease db)
     (princ (strcat "\nShape " nam " added to " (vl-filename-base path) ".dwg."))
    )
  )
  res
)

;;;  Open the library path in AutoCAD (or switch to it when it is open), to edit its shapes:
(defun Agl:QuickShapeOpen (path / db)
  (if (setq db (Agl:QuickShapeDb path))
    (if (cadr db)
      (progn
        (Agl:QuickShapeRelease db)
        (vl-catch-all-apply
          'vla-Activate
          (list (vla-Open (vla-get-Documents (vlax-get-acad-object)) path :vlax-false))
        )
      )
      (vl-catch-all-apply 'vla-Activate (list (car db)))
    )
  )
)

;;-------------------------=={ Draw }==------------------------;;

;;  The application of the data that place a piece of a component (Agl:QuickShapePiece): a
;;  world point (1011) and a world direction (1013), which AutoCAD moves and turns with the
;;  object, never written in the AggioCad data (strings only):
(setq *qs:pieceapp* "AGGIOCAD_PIECE")

;;;  T when the entity e is a reference of the temporary block of the shape:
(defun Agl:QuickShapeRef-p (e)
  (and e
       (= "INSERT" (cdr (assoc 0 (entget e))))
       (= (strcase *qs:tmp*) (strcase (cdr (assoc 2 (entget e)))))
  )
)

;;;  Explode the reference ref of the shape and hatch its objects with the material mat (see
;;;  Remote>>Agl:MaterialHatch: the closed curves are hatched, the other objects are linework),
;;;  the reference erased. A component of the catalogs (qs:tags, its Component and Size, given
;;;  by Agl:ToolRun or Agl:ComponentSize): every object made carries them in its AggioCad data,
;;;  with the piece they make (Piece, the handle of the reference: never given again in the
;;;  drawing), and the point and the angle of the piece in the data of *qs:pieceapp* (a world
;;;  point and a world direction, moved and turned with the object), so the piece can be drawn
;;;  again at another size where it is now (Agl:ComponentSize). Returns the objects made:
(defun Agl:QuickShapePiece (ref mat / obj at dir mark made)
  (setq obj  (vlax-ename->vla-object ref)
        at   (vlax-get obj 'InsertionPoint)
        dir  (polar '(0.0 0.0 0.0) (vla-get-Rotation obj) 1.0)
        mark ref
  )
  (Remote>>Agl:MaterialHatch mat (mapcar 'vlax-vla-object->ename (vlax-invoke obj 'Explode)))
  (while (setq mark (entnext mark))
    (if (not (member (cdr (assoc 0 (entget mark))) '("ATTRIB" "VERTEX" "SEQEND")))
      (setq made (cons mark made))
    )
  )
  (if qs:tags
    (progn
      (if (not (tblsearch "APPID" *qs:pieceapp*)) (regapp *qs:pieceapp*))
      (foreach e made
        (Remote>>Agl:MaterialTagPut e (append qs:tags (list (cons "Piece" (cdr (assoc 5 (entget ref)))))))
        (vl-catch-all-apply
          'vla-SetXData
          (list (vlax-ename->vla-object e)
                (vlax-make-variant (vlax-safearray-fill (vlax-make-safearray vlax-vbInteger '(0 . 2)) '(1001 1011 1013)))
                (vlax-make-variant
                  (vlax-safearray-fill (vlax-make-safearray vlax-vbVariant '(0 . 2))
                                       (list *qs:pieceapp* (vlax-3d-point at) (vlax-3d-point (list (car dir) (cadr dir) 0.0)))
                  )
                )
          )
        )
      )
    )
  )
  (vla-Delete obj)
  (reverse made)
)

;;;  Insert the shape of the preset rec until Enter / Esc: each one is dragged into place (point,
;;;  then rotation), exploded and hatched with the material mat (Agl:QuickShapePiece):
(defun Agl:QuickShape (rec mat / *error* doc lyr scl prev ref n lk:ask lk:asked)

  ;;;  Escape or an error: the current layer given back, the shape purged, the undo mark closed,
  ;;;  the message said unless the user cancelled.
  (defun *error* (msg)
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
  (if (not (Agl:QuickShapeDefine (nth 4 rec)))
    (alert (strcat "\nError: the shape " (nth 4 rec) " of the preset \"" (nth 2 rec) "\" was not found."
                   "\nPick another one in Agl-QuickShape."
           )
    )
    (progn
      ;;  A layer it draws on that is off or frozen: asked (Remote>>Agl:LayerKeyAskHidden), those
      ;;  of its outlines and of its hatch first (before the current layer is kept, so a
      ;;  phase picked keeps its layer):
      (setq lk:ask T)
      (foreach k (list (nth 7 mat) (nth 8 mat)) (if (and k (/= "" k)) (Remote>>Agl:LayerKeyLayer k)))
      (setq scl (cond ((distof (nth 5 rec))) (1.0))
            n   0
            lyr (getvar "CLAYER")
      )
      (vl-catch-all-apply 'setvar (list "CLAYER" (Remote>>Agl:LayerKeyLayer (nth 7 mat))))
      (princ (strcat "\nQuick Shape - " (nth 2 rec) " (Enter or Esc to stop):"))
      (while
        (progn
          (setq prev (entlast))
          (command "_.-INSERT" *qs:tmp* "_S" scl pause pause)
          ;;  Enter at the insertion point: cancel what is left of the command:
          (if (= 1 (logand 1 (getvar "CMDACTIVE"))) (command))
          (and (not (equal prev (setq ref (entlast)))) (Agl:QuickShapeRef-p ref))
        )
        (Agl:QuickShapePiece ref mat)
        (setq n (1+ n))
      )
      (setvar "CLAYER" lyr)
      (setq lyr nil)
      (Agl:QuickShapePurge)
      (princ (strcat "\n" (itoa n) " shape(s) inserted."))
    )
  )
  (vla-EndUndoMark doc)
  (princ)
)

;;;  Draw a preset: its material gives the hatch (the hatch preset of its view, Cut or
;;;  Surface), the preset its border (put in the border columns of the material, always a
;;;  border). Its hatches carry their material, the tool and the preset (mt:tag, see
;;;  Remote>>Agl:MaterialTagSet):
(defun Agl:QuickShapeRun (rec / mat mt:tag)
  (if (setq mat (Remote>>Agl:MaterialGetAs (nth 3 rec) (nth *qs:view* rec)))
    (progn
      (Agl:QuickShapeRecentAdd (car rec))
      (setq mt:tag (list (cons "Tool" "QuickShape") (cons "Preset" (car rec))))
      (Agl:QuickShape rec (Agl:QuickShapeMat mat rec))
    )
    (alert (strcat "\nError: the material of the preset \""
                   (nth 2 rec)
                   "\" no longer exists ("
                   (nth 3 rec)
                   ").\nPick another one in Agl-QuickShape."
           )
    )
  )
)

;;;  The ids of the presets drawn last in this session, the last one first (12 at most), for
;;;  the Recent group and order of the Gallery (Agl-Gallery): kept on the blackboard,
;;;  so every drawing of the session shares them, never saved (as *qd:recent* of Quick Draw):
(defun Agl:QuickShapeRecent ()
  (vl-bb-ref '*qs:recent*)
)

;;;  Put the shape id first in the recent shapes (*qs:recent*, on the blackboard), twelve at most.
(defun Agl:QuickShapeRecentAdd (id / l u res)
  (setq u (strcase id)
        l (cons id (vl-remove-if '(lambda (x) (= u (strcase x))) (Agl:QuickShapeRecent)))
  )
  (while (and l (< (length res) 12))
    (setq res (cons (car l) res)
          l   (cdr l)
    )
  )
  (vl-bb-set '*qs:recent* (reverse res))
)

;;-------------------------=={ Presets }==------------------------;;

;;  A preset is a list of strings (see Remote\Agl-Presets.lsp for the preset engine):
;;  (id group name material shape scale outline-key border-settings...)
;;  id is the id of a default preset (e.g. "qs-Stud2x4", run by Pst-QuickShapeStud2x4), or
;;  a custom id (cu-...). material is the id of a material (see Remote\Agl-Materials.lsp), shape
;;  a shape "<Library>|<Block>", scale the insertion scale (on top of the block units).
;;  The border of the preset (outline-key and its optional settings, index 6 to 16: the values
;;  of the border columns of a material, see *mt:bordertiles*). A shape always has its border
;;  (no No border). A preset of an older file, without it, gets the border of its material.
;;  Then its view (index 17), the hatch preset of its material it is drawn with: Cut (in
;;  section) or Surface (in elevation).
;;  The presets are saved to Res\QuickShape.csv (spec in Remote\Agl-QuickShapePresets.lsp).

;;  The border columns of a preset start at 6 (see Remote>>Agl:MaterialBorderTiles):
(setq *qs:border* 6)

;;  The view of a preset (see Remote>>Agl:MaterialView):
(setq *qs:view* 17)

;;;  The material mat with the border of the preset r (always a border):
(defun Agl:QuickShapeMat (mat r)
  (Remote>>Agl:MaterialBorderPut mat r *qs:border* nil)
)

;;;  Values of a row of the presets file (its 18 columns): scale "1" when it is not a number
;;;  greater than 0, the border checked as that of a material (see Remote>>Agl:MaterialFix).
;;;  A row of a file without the border columns (no outline key) gets the border of its
;;;  material. Its group as in the groups (any case; a group not listed there is kept, see
;;;  Remote>>Agl:GroupCase). Its view Cut or Surface (an older file: Surface in the Elevation
;;;  group), its material and view after *mt:moved*:
(defun Agl:QuickShapeFix (row / m)
  (while (< (length row) 18) (setq row (append row (list ""))))
  (setq row (Remote>>Agl:ListSubst row 1 (Remote>>Agl:GroupCase (nth 1 row))))
  (setq row (Remote>>Agl:ListSubst row *qs:view* (Remote>>Agl:MaterialView (nth *qs:view* row) (nth 1 row)))
        m   (Remote>>Agl:MaterialMoved (nth 3 row) (nth *qs:view* row))
        row (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst row 3 (car m)) *qs:view* (cadr m))
  )
  (if (not (and (distof (nth 5 row)) (< 0 (distof (nth 5 row)))))
    (setq row (Remote>>Agl:ListSubst row 5 "1"))
  )
  (if (= "" (nth *qs:border* row))
    (setq row (Remote>>Agl:MaterialBorderOf row (cond ((Remote>>Agl:MaterialGet (nth 3 row))) (*mt:new*)) *qs:border* nil))
  )
  (Remote>>Agl:MaterialBorderOf row (Remote>>Agl:MaterialFix (Agl:QuickShapeMat *mt:new* row)) *qs:border* nil)
)

;;;  A default preset (id group name material shape scale): the border of its default
;;;  material (its hatch preset in Res\HatchPresets.csv as shipped, see Remote>>Agl:MaterialDefs):
(defun Agl:QuickShapeDefault (row)
  (while (< (length row) 18) (setq row (append row (list ""))))
  (Agl:QuickShapeFix
    (Remote>>Agl:MaterialBorderOf row (cond ((assoc (nth 3 row) (Remote>>Agl:MaterialDefs))) (*mt:new*)) *qs:border* nil)
  )
)

;;  Default presets, restored by the Reset Selected and Reset All buttons: those of
;;  *qs:defrows* given their border (the same list as DefRows in Installer\Core\Data\ShapeTab.cs):
(setq *qs:defrows*
  '(("qs-Stud2x4" "Section" "Stud 2x4" "mt-WoodFrame" "Shapes|Stud-2x4" "1")
    ("qs-Stud2x6" "Section" "Stud 2x6" "mt-WoodFrame" "Shapes|Stud-2x6" "1")
    ("qs-Stud2x8" "Section" "Stud 2x8" "mt-WoodFrame" "Shapes|Stud-2x8" "1")
    ("qs-BrickModular" "Section" "Brick Modular" "mt-Brick" "Shapes|Brick-Modular" "1")
    ("qs-CMU8" "Section" "CMU 8 in" "mt-CMU" "Shapes|CMU-8" "1")
    ("qs-HSS4x4" "Section" "HSS 4x4x1/4" "mt-Steel" "Shapes|HSS-4x4-0.25" "1")
   )
)
(setq *qs:defaults* (mapcar 'Agl:QuickShapeDefault *qs:defrows*))

;;;  Read the presets file. Default presets missing from the file are added with their default values:
(defun Agl:QuickShapeRead ()
  (Remote>>Agl:PresetRead "QuickShape" *qs:defaults* 'Agl:QuickShapeFix)
)

;;;  Return the preset id, with the values edited by the user:
(defun Agl:QuickShapeGet (id)
  (Remote>>Agl:PresetGet "QuickShape" *qs:defaults* 'Agl:QuickShapeFix id)
)

;;-------------------------=={ Window }==------------------------;;

;;;  Show the Quick Shape window (Res\Agl-QuickShape.xaml, a tab of the Manager). Shown by
;;;  AggioCad.Windows.dll, its presets made into rows, read back, checked and saved with the
;;;  aliases by AggioCad.Core.dll with no Lisp in between (Agl:ShapeWindow:
;;;  Installer\Windows\PresetTabs.cs, Installer\Core\Data\ShapeTab.cs, the same values as the
;;;  preset engine gave, checked by the witness files, section qstab). The Lisp gives it what
;;;  only the Lisp has (Agl:QuickShapeTabCtx): the layer keys, then, asked once when the window
;;;  opens (status -3, so a click of the Manager is answered at once), the units of the
;;;  patterns of the previews, the names an alias cannot take and the shapes of the libraries
;;;  (Agl:QuickShapeTabOnce); it tells which new aliases are commands of AutoCAD (status -4:
;;;  getcname, their names given) and runs the buttons that need it (Agl:QuickShapeTabCode), the
;;;  window then shown again on the presets being edited. Code 4 (Open library): the presets
;;;  saved, the library of the shape shown is opened. A materials file of DynALisp 1.1 is
;;;  split first (the Core reads the files written). Draw and Save write the presets file and
;;;  the aliases; returns the preset to draw on Draw (its row), nil on Save and Cancel:
(defun Agl:QuickShapeDialog (/ file path tabs more res sta add once)
  (setq file "Agl-QuickShape.xaml"
        path (Agl:WinFile file)
        tabs (Agl:WinTab-p file)
        more T
  )
  (Remote>>Agl:MaterialMigrate)
  (cond
    ((not (and Agl:ShapeWindow Agl:PresetTabPats))
     (princ "\n--> Quick Shape needs AggioCad.Windows.dll and AggioCad.Core.dll (not blocked by SECURELOAD).")
     nil
    )
    ((not path) (princ (strcat "\n--> Window file not found: " file)) nil)
    (T
     (if tabs (setq *agl:wintab* nil))
     (while more
       (setq res  (Remote>>Agl:ManagerTimed "Window shown (Core)" 'Agl:ShapeWindow (list path (Agl:QuickShapeTabCtx path tabs (if add add once))))
             sta  (car res)
             more nil
             add  nil
       )
       (cond
         ((= -3 sta) (setq once (Agl:QuickShapeTabOnce) more T))
         ((= -4 sta)
          (setq add  (list '("resume" . T) (cons "cmdnames" (vl-remove-if-not 'getcname (cdr (assoc "names" (cdr res))))))
                more T
          )
         )
         ((and sta (<= 3 sta) (/= 4 sta) (/= *agl:wintabcode* sta))
          (setq add  (cons '("resume" . T) (Agl:QuickShapeTabCode sta res))
                more T
          )
         )
       )
     )
     (if (= -2 sta) (princ "\n--> The materials could not be read: see Pst-DiagnosticsAggioCad."))
     ;;  Another tab of the Manager picked (see *agl:wintabs* in AggioCad.mnl):
     (if (and tabs (= *agl:wintabcode* sta)) (setq *agl:wintab* (atoi (cond ((cdr (assoc "tab" (cdr res)))) ("0")))))
     ;;  Saved: what the Lisp kept of the presets is made again (see Agl:CsvWrite), the
     ;;  commands of the custom presets and the aliases follow the files saved:
     (if (assoc "written" (cdr res))
       (progn
         (setq *pst:readcache* nil)
         (vl-bb-set '*agl:datawrites* (1+ (cond ((vl-bb-ref '*agl:datawrites*)) (0))))
         (if Agl:DynApply (progn (Agl:DynApply) (Agl:AliasApply)))
       )
     )
     (if (= 4 sta) (Agl:QuickShapeOpen (car (Agl:QuickShapeSplit (nth 4 (cdr (assoc "shown" (cdr res))))))))
     (if (= 1 sta) (cdr (assoc "shown" (cdr res))))
    )
  )
)

;;;  What the Quick Shape window gets from the Lisp at each call (see
;;;  Installer\Windows\PresetTabs.cs), on the window file path, with the tabs of the Manager
;;;  (tabs T), and more (what Agl:QuickShapeTabOnce gives, what a button gives the window shown
;;;  again): the system variables, the default Show group, the layer keys, the tabs and the
;;;  Open Docs buttons:
(defun Agl:QuickShapeTabCtx (path tabs more)
  (append
    (list (cons "contents" *agl:contents)
          (cons "vars" (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN")))
          (cons "shw" (cond ((getenv "DynalispPresetShowQuickShape")) ("")))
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

;;;  What the window asks for when it opens (status -3): the units of the patterns of the
;;;  materials (their previews, Remote>>Agl:MaterialTabUnits), the names an alias cannot take
;;;  (Remote>>Agl:PresetCmdsTaken) and the shapes of the libraries (Agl:QuickShapeList):
(defun Agl:QuickShapeTabOnce ()
  (list (cons "pats" (mapcar 'Remote>>Agl:MaterialTabUnits (Agl:PresetTabPats *agl:contents (getvar "DIMZIN") "QuickShape")))
        (cons "taken" (Remote>>Agl:PresetCmdsTaken))
        (cons "shapes" (Agl:QuickShapeList))
  )
)

;;;  The codes of the buttons that need the Lisp (sta, the window answer res: its preset shown
;;;  r), run here; what the window shown again is given ((key . value) ...: the groups renamed,
;;;  the values given to the presets selected, the shapes read again):
;;;  8 the Preset Groups window; 9 the Materials window on the material of r, the material
;;;  selected on OK given to column 3; 3 Add shape from selection, the new shape added to the
;;;  library of the shape of r and given to column 4; *mt:borderkeypick* the Layer Keys window
;;;  on the layer key of the border, the key double-clicked there given to it; *mt:colorpick*
;;;  the color window of AutoCAD on the color of the border, the color picked given, its
;;;  checkbox checked:
(defun Agl:QuickShapeTabCode (sta res / r ren v)
  (setq r (cdr (assoc "shown" (cdr res))))
  (cond
    ((= 8 sta)
     (setq ren (Remote>>Agl:GroupsDialogOf (cdr (assoc "counts" (cdr res))) nil))
     (list (cons "renames" (if (listp ren) ren)))
    )
    ((not r) nil)
    ((= 9 sta)
     (if (setq v (Remote>>Agl:MaterialDialog (nth 3 r))) (list (cons "put" (list (cons 3 (car v))))))
    )
    ((= 3 sta)
     (if (setq v (Agl:QuickShapeAdd (car (Agl:QuickShapeSplit (nth 4 r)))))
       (list (cons "put" (list (cons 4 v))) (cons "shapes" (Agl:QuickShapeList)))
     )
    )
    ((= *mt:borderkeypick* sta)
     (if (setq v (Remote>>Agl:LayerKeyPick (nth *qs:border* r))) (list (cons "put" (list (cons *qs:border* v)))))
    )
    ((= *mt:colorpick* sta)
     (if (setq v (Remote>>Agl:MaterialColorPick (nth (+ *qs:border* 2) r)))
       (list (cons "put" (list (cons (+ *qs:border* 2) v) (cons (+ *qs:border* 1) "1"))))
     )
    )
  )
)

;;-------------------------=={ Commands }==------------------------;;

;;; Quick Shape
;;; Opens a dialog to edit, create and draw the quick shape presets.
(defun c:Agl-QuickShape ()
  (Remote>>Agl:Manager "QuickShape")
  (princ)
)

;;; Quick Shape Stud 2x4
;;; Inserts 2x4 studs in section, filled with the wood frame hatch.
(defun c:Pst-QuickShapeStud2x4 () (Agl:QuickShapeRun (Agl:QuickShapeGet "qs-Stud2x4")))

;;; Quick Shape Stud 2x6
;;; Inserts 2x6 studs in section, filled with the wood frame hatch.
(defun c:Pst-QuickShapeStud2x6 () (Agl:QuickShapeRun (Agl:QuickShapeGet "qs-Stud2x6")))

;;; Quick Shape Stud 2x8
;;; Inserts 2x8 studs in section, filled with the wood frame hatch.
(defun c:Pst-QuickShapeStud2x8 () (Agl:QuickShapeRun (Agl:QuickShapeGet "qs-Stud2x8")))

;;; Quick Shape Brick Modular
;;; Inserts modular bricks in section, filled with the brick hatch.
(defun c:Pst-QuickShapeBrickModular () (Agl:QuickShapeRun (Agl:QuickShapeGet "qs-BrickModular")))

;;; Quick Shape CMU 8 in
;;; Inserts 8 in concrete masonry units in plan section (with their cores), filled with the CMU hatch.
(defun c:Pst-QuickShapeCMU8 () (Agl:QuickShapeRun (Agl:QuickShapeGet "qs-CMU8")))

;;; Quick Shape HSS 4x4
;;; Inserts 4x4x1/4 steel tubes in section, filled with the steel hatch.
(defun c:Pst-QuickShapeHSS4x4 () (Agl:QuickShapeRun (Agl:QuickShapeGet "qs-HSS4x4")))
