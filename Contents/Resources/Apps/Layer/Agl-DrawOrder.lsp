;; Agl-DrawOrder - Stack the objects of the drawing by layer level: annotation on top, hatches at the bottom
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
;;  Based on Layer Draw Order (LDOrder) by Lee Mac, Copyright (C) 2011 - www.lee-mac.com
;;
;;-------------------------=={ End of Licence }==------------------------;;

;;  The levels (rules of the presets, Modules\Dynalisp\Res\DrawOrder\<preset>.csv) are in
;;  Resources\Remote\Agl-DrawOrder.lsp, loaded at startup, and auto draw order is
;;  done by the reactors of AggioCad.Windows.dll (Installer\Windows\Reactors.cs, while the
;;  DynALisp reactors are on, see Agl-Settings), so that it works in every drawing without
;;  running a command first.

;;  The header of a preset file, the types of the rules and the sorts of the window:
(setq *ldo:header*  '("Name" "Level" "Layers" "Objects" "Description" "Order")
      ;;  Rule types, from the cells used to match objects (see ldo:type):
      *ldo:types*   '("Layers" "Objects" "Layers + objects" "All objects")
      ;;  Sorts of the rule list (see ldo:before), Move Up / Down work in the first two:
      *ldo:sorts*   '("Level" "Order" "Type" "Name")
      ;;  Objects of the Objects list, by product (the Product list), followed by the product
      ;;  "In this drawing" (the object types the drawing has, see ldo:winproducts):
      ;;  ((product (label . DXF object types wildcard) ...) ...)
      ;;  Only the objects whose stacking shows in a 2D view are listed: annotation, linework,
      ;;  fills and masks, images, blocks (construction lines, cameras, lights, section planes
      ;;  or single surface types are left out). AutoCAD: the groups, then each object type
      ;;  after a separator (an item without wildcard, that cannot be picked).
      ;;  The other products name their objects with a prefix (AEC_ Architecture, AECB_ MEP,
      ;;  AECC_ Civil 3D, ACPP Plant 3D P&ID, ACM Mechanical) that their groups match with
      ;;  wildcards, their object names changing between releases. The Architecture groups
      ;;  follow the cut plane of the plan views: the objects it cuts, those below it, those
      ;;  above it. Draw order moves a whole object: the components of an object (cut lines,
      ;;  hatch, lines above the cut plane) are drawn by its display representation. Without
      ;;  the product or its object enabler, these objects are proxies (ACAD_PROXY_ENTITY).
      *ldo:catalog* '(("AutoCAD"
                       ("Annotation"
                        . "TEXT,MTEXT,ARCALIGNEDTEXT,*DIMENSION,*LEADER,TOLERANCE,ACAD_TABLE,ATTDEF"
                       )
                       ("Text" . "TEXT,MTEXT,ARCALIGNEDTEXT")
                       ("Dimensions" . "*DIMENSION")
                       ("All leaders" . "*LEADER")
                       ("Fills and masks" . "HATCH,MPOLYGON,SOLID,TRACE,WIPEOUT")
                       ("Hatches and gradients" . "HATCH,MPOLYGON")
                       ("Images and underlays" . "IMAGE,*UNDERLAY,POINTCLOUD*")
                       ("Lineworks" . "LINE,ARC,CIRCLE,ELLIPSE,SPLINE,LWPOLYLINE,POLYLINE,MLINE")
                       ("3D objects" . "3DSOLID,*SURFACE,MESH,3DFACE,BODY")
                       ("------  Object types  ------")
                       ("Arcs" . "ARC")
                       ("Arc-aligned text" . "ARCALIGNEDTEXT")
                       ("Attribute definitions" . "ATTDEF")
                       ("Blocks and xrefs" . "INSERT")
                       ("Circles" . "CIRCLE")
                       ("DGN underlays" . "DGNUNDERLAY")
                       ("DWF underlays" . "DWFUNDERLAY")
                       ("Ellipses" . "ELLIPSE")
                       ("Tolerances" . "TOLERANCE")
                       ("Hatches" . "HATCH")
                       ("Leaders" . "LEADER")
                       ("Lines" . "LINE")
                       ("Mtext" . "MTEXT")
                       ("Multileaders" . "MULTILEADER")
                       ("Multilines" . "MLINE")
                       ("Multi-polygons" . "MPOLYGON")
                       ("OLE objects" . "OLE2FRAME,OLEFRAME")
                       ("PDF underlays" . "PDFUNDERLAY")
                       ("Point clouds" . "POINTCLOUD,POINTCLOUDEX")
                       ("Polylines" . "LWPOLYLINE")
                       ("Heavy and 3D polylines" . "POLYLINE")
                       ("Proxy objects" . "ACAD_PROXY_ENTITY")
                       ("Raster images" . "IMAGE")
                       ("Regions" . "REGION")
                       ("Remote text" . "RTEXT")
                       ("2D solid fills" . "SOLID")
                       ("Splines" . "SPLINE")
                       ("Tables" . "ACAD_TABLE")
                       ("Single-line text" . "TEXT")
                       ("Traces" . "TRACE")
                       ("Wipeouts" . "WIPEOUT")
                      )
                      ("AutoCAD Architecture"
                       ("All Architecture objects" . "AEC_*")
                       ("Cut objects" . "AEC_*WALL*,AEC_*MEMBER*")
                       ("Openings" . "AEC_*DOOR*,AEC_*WINDOW*,AEC_*OPENING*")
                       ("Below cut plane objects" . "AEC_*STAIR*,AEC_*RAILING*,AEC_SLAB*")
                       ("Above cut plane objects" . "AEC_*ROOF*,AEC_*CEILING*")
                       ("Spaces and zones" . "AEC_*SPACE*,AEC_*ZONE*")
                       ("Mass elements" . "AEC_*MASS*")
                       ("Annotation objects" . "AEC_*MVBLOCK*,AEC_*SCHEDULE*,AEC_*DIM*,AEC_*GRID*")
                       ("Sections and elevations" . "AEC_*SECTION*,AEC_*ELEV*")
                      )
                      ("AutoCAD MEP"
                       ("All MEP objects" . "AECB_*")
                       ("Ducts" . "AECB_*DUCT*")
                       ("Pipes and plumbing" . "AECB_*PIPE*,AECB_*PLUMBING*")
                       ("Trays and conduits" . "AECB_*CABLETRAY*,AECB_*CONDUIT*")
                       ("Equipment" . "AECB_*MVPART*")
                       ("Electrical objects" . "AECB_*DEVICE*,AECB_*PANEL*,AECB_*WIRE*")
                       ("Schematics" . "AECB_*SCHEMATIC*")
                      )
                      ("Civil 3D"
                       ("All Civil 3D objects" . "AECC_*")
                       ("Surfaces" . "AECC_*SURFACE*")
                       ("Points" . "AECC_*POINT*")
                       ("Alignments" . "AECC_*ALIGNMENT*")
                       ("Profiles" . "AECC_*PROFILE*")
                       ("Sections" . "AECC_*SAMPLE*,AECC_*SECTION*")
                       ("Corridors" . "AECC_*CORRIDOR*")
                       ("Parcels" . "AECC_*PARCEL*")
                       ("Grading objects" . "AECC_*FEATURE*,AECC_*GRADING*,AECC_*SURVEY*,AECC_*FIGURE*")
                       ("Pipe networks" . "AECC_*PIPE*,AECC_*STRUCTURE*,AECC_*PRESSURE*")
                       ("Labels and tables" . "AECC_*LABEL*,AECC_*TABLE*")
                      )
                      ("Plant 3D P&ID" ("All P&ID objects" . "ACPP*"))
                      ("AutoCAD Mechanical"
                       ("All Mechanical objects" . "ACM*")
                       ("Annotation objects"
                        . "ACM*DIM*,ACM*BALLOON*,ACM*PARTLIST*,ACM*SYMBOL*"
                       )
                      )
                     )
)

;;-------------------------=={ Rules }==------------------------;;

;;;  Default rules as rows of a preset file:
(defun ldo:defaults ()
  (mapcar '(lambda (r) (list (car r) (itoa (cadr r)) (nth 2 r) (nth 3 r) (nth 4 r) (itoa (nth 5 r)))) *do:defaults*)
)

;;;  Rows of a preset file as they are written: ((name level layers objects description
;;;  order) ...), every cell a string. A file without the Order column gets one (see
;;;  Remote>>Agl:DrawOrderFill):
(defun ldo:read (fle / lst)
  (foreach r (Agl:CsvRead fle 6)
    (if (/= "" (car r)) (setq lst (cons r lst)))
  )
  (Remote>>Agl:DrawOrderFill (reverse lst))
)

;;;  Order of a new rule: 10 after the highest order of the rules (999 at most):
(defun ldo:nextorder ()
  (itoa (min 999 (+ 10 (apply 'max (cons 0 (mapcar '(lambda (r) (atoi (nth 5 r))) ldo:lst))))))
)

;;;  Every preset: ((name . rows) ...), a Default preset with the default rules when there
;;;  is no preset file yet:
(defun ldo:presets (/ lst)
  (foreach n (Remote>>Agl:DrawOrderPresets)
    (setq lst (cons (cons n (ldo:read (Remote>>Agl:DrawOrderPresetFile n))) lst))
  )
  (cond
    ((reverse lst))
    ((list (cons "Default" (ldo:defaults))))
  )
)

;;;  Write the presets: the files of the presets old (names when the window opened) that
;;;  were deleted or renamed are deleted, every preset of sets ((name . rows) ...) is
;;;  written. Returns the names of the files that could not be written (open in Excel):
(defun ldo:save (sets old / err)
  ;;  The presets are saved in the user copy of the folder (made the first time):
  (Remote>>Agl:DrawOrderDirW)
  (foreach n old
    (if (not (member n (mapcar 'car sets))) (vl-file-delete (Remote>>Agl:DrawOrderPresetFile n)))
  )
  (foreach s sets
    (if (not (Agl:CsvWrite (cons *ldo:header* (cdr s)) (Remote>>Agl:DrawOrderPresetFile (car s))))
      (setq err (cons (car s) err))
    )
  )
  (setq *do:stamp* nil)
  (reverse err)
)

;;;  Type of a row, index in *ldo:types*: 0 matches layers, 1 object types, 2 both,
;;;  3 every object (Layers and Objects empty):
(defun ldo:type (r)
  (cond
    ((and (/= "" (nth 2 r)) (/= "" (nth 3 r))) 2)
    ((/= "" (nth 2 r)) 0)
    ((/= "" (nth 3 r)) 1)
    (3)
  )
)

;;;  Restack model space and every layout with rules (nil: the rules of the active preset) as
;;;  one undo step. The drawing is regenerated so the new order shows (when the window is
;;;  open and it cannot be done, ldo:regen is set). Returns the message to show:
(defun ldo:apply (rules / doc n)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (vla-StartUndoMark doc)
  (setq n (Remote>>Agl:DrawOrderApply nil rules))
  (vla-EndUndoMark doc)
  (if (vl-catch-all-error-p (vl-catch-all-apply 'vla-Regen (list doc acAllViewports)))
    (setq ldo:regen t)
  )
  (strcat "Draw order applied: "
          (itoa n)
          " object(s) restacked in model space, "
          (itoa (length (layoutlist)))
          " layout(s) and "
          (itoa (length (Remote>>Agl:DrawOrderBlocks)))
          " block definition(s)."
  )
)

;;-------------------------=={ Window }==------------------------;;

;;  The Draw Order window, Res\Agl-DrawOrder.xaml. The rules of the preset shown are the rows
;;  of its list "rules", edited in the window (Installer\Windows\Engine\Rows.cs): the 6 cells
;;  of a rule (name level layers objects description order), then 6 the number of objects of
;;  the drawing it gives its level to, 7 the product of its objects (the Product list, which
;;  lists the objects of that product), 8 those objects by type and layer, 9 its place in the
;;  preset file (kept when the list is sorted; "" for a rule added). Several rules can be
;;  selected and edited at once (see Conventions/Windows.md): a value changed goes to every
;;  rule selected, the name and Copy for one rule only. Every other button closes the window
;;  with its number; c:Agl-DrawOrder does what it asks and shows it again.
;;
;;  The functions below use the local variables of c:Agl-DrawOrder: ldo:sets (every preset
;;  being edited: ((name . rows) ...), its rows the 6 cells), ldo:pst (index of the preset
;;  shown), ldo:lst (the rows of the window of the preset shown), ldo:sel (indexes of the
;;  rows selected, the one shown first), ldo:sort (the sort, index in *ldo:sorts*),
;;  ldo:pref / ldo:dwg (the preferred preset and the preset of the drawing, nil: it uses the
;;  preferred one), ldo:found (what the rules give their level to, see ldo:scan),
;;  ldo:dwgtypes (the object types of the drawing, see ldo:dwgitems), ldo:ents (the objects
;;  of each rule, see ldo:scan), ldo:defs (the default rules, counted once), ldo:msg /
;;  ldo:err (what the window says).

;;;  The 6 cells of a rule, as a preset file keeps them, of a row of the window:
(defun ldo:six (r)
  (list (vl-string-trim " \t" (car r))
        (itoa (atoi (vl-string-left-trim "+" (cadr r))))
        (vl-string-trim " \t" (nth 2 r))
        (strcase (vl-string-trim " \t" (nth 3 r)))
        (nth 4 r)
        (itoa (atoi (vl-string-left-trim "+" (nth 5 r))))
  )
)

;;;  The rows of a preset as the window compares them (their 6 cells):
(defun ldo:norm (rows)
  (mapcar 'ldo:six (Remote>>Agl:DrawOrderFill rows))
)

;;;  The products of the Product list: ((product (label . wildcard) ...) ...): Any object, the
;;;  products of *ldo:catalog* (without its separators, a wildcard listed already left out),
;;;  In this drawing (the object types of the drawing no item names) and Custom (the objects of
;;;  a rule of a preset, typed in its file, that no item names), so a wildcard is in one item:
(defun ldo:winproducts (/ seen res items)
  (setq seen '("")
        res  (list (list "Any object" (cons "(Any object)" "")))
  )
  (foreach c *ldo:catalog*
    (setq items nil)
    (foreach it (cdr c)
      (if (and (cdr it) (not (member (strcase (cdr it)) seen)))
        (setq items (cons (cons (car it) (strcase (cdr it))) items)
              seen  (cons (strcase (cdr it)) seen)
        )
      )
    )
    (setq res (cons (cons (car c) (reverse items)) res))
  )
  (setq items nil)
  (foreach it (ldo:dwgitems)
    (if (not (member (cdr it) seen)) (setq items (cons it items) seen (cons (cdr it) seen)))
  )
  (if items (setq res (cons (cons "In this drawing" (reverse items)) res)))
  (setq items nil)
  (foreach s ldo:sets
    (foreach r (cdr s)
      (if (not (member (strcase (nth 3 r)) seen))
        (setq items (cons (cons (strcat "Custom: " (nth 3 r)) (strcase (nth 3 r))) items)
              seen  (cons (strcase (nth 3 r)) seen)
        )
      )
    )
  )
  (if items (setq res (cons (cons "Custom" (reverse items)) res)))
  (reverse res)
)

;;;  The product of the objects val (the first one that names them):
(defun ldo:winprd (val prods)
  (cond
    ((vl-some '(lambda (p) (if (member (strcase val) (mapcar 'cdr (cdr p))) (car p))) prods))
    ("Any object")
  )
)

;;;  Object types of the drawing, one item each (TYPE . TYPE), sorted. The drawing is read
;;;  once per window (ldo:dwgtypes: (T type ...)). Viewports and the objects whose stacking
;;;  does not show in a 2D view (cameras, lights, section planes, construction lines,
;;;  points...) are left out:
(defun ldo:dwgitems (/ ss i typ lst)
  (if (not ldo:dwgtypes)
    (progn
      (if (setq ss (ssget "_X" '((-4 . "<NOT") (0 . "VIEWPORT") (-4 . "NOT>"))))
        (repeat (setq i (sslength ss))
          (if
            (not (or (member (setq typ (cdr (assoc 0 (entget (ssname ss (setq i (1- i))))))) lst)
                     (wcmatch typ "CAMERA,LIGHT,SECTION,GEOPOSITIONMARKER,HELIX,XLINE,RAY,POINT")
                 )
            )
            (setq lst (cons typ lst))
          )
        )
      )
      (setq ldo:dwgtypes (cons t (acad_strlsort lst)))
    )
  )
  (mapcar '(lambda (s) (cons s s)) (cdr ldo:dwgtypes))
)

;;;  What the rules of the rows give their level to: ((k count ((type . layer) . count) ...)
;;;  ...), k the index of a row, -1 for the objects no rule matches, and their objects kept
;;;  in ldo:ents: ((k ename ...) ...), to select them:
(defun ldo:scan (rows / i rules ss n e ed k p q res)
  (setq i -1)
  (foreach r (Remote>>Agl:DrawOrderFill (mapcar 'ldo:six rows))
    (setq i (1+ i))
    (if (/= "" (car r))
      (setq rules (cons (list (car r) (atoi (cadr r)) (strcase (nth 2 r)) (strcase (nth 3 r)) (nth 4 r) (atoi (nth 5 r)) i)
                        rules
                  )
      )
    )
  )
  (setq rules   (reverse rules)
        ldo:ents nil
  )
  (if (setq ss (ssget "_X" '((-4 . "<NOT") (0 . "VIEWPORT") (-4 . "NOT>"))))
    (repeat (setq n (sslength ss))
      (setq e  (ssname ss (setq n (1- n)))
            ed (entget e)
            k  (cond ((nth 6 (Remote>>Agl:DrawOrderRule (strcase (cdr (assoc 8 ed))) (cdr (assoc 0 ed)) rules))) (-1))
            p  (cons (cdr (assoc 0 ed)) (cdr (assoc 8 ed)))
      )
      (if (setq q (assoc k res))
        (setq res (subst (list k
                               (1+ (cadr q))
                               (if (assoc p (caddr q))
                                 (subst (cons p (1+ (cdr (assoc p (caddr q))))) (assoc p (caddr q)) (caddr q))
                                 (cons (cons p 1) (caddr q))
                               )
                         )
                         q
                         res
                  )
        )
        (setq res (cons (list k 1 (list (cons p 1))) res))
      )
      (setq ldo:ents (if (assoc k ldo:ents)
                       (subst (cons k (cons e (cdr (assoc k ldo:ents)))) (assoc k ldo:ents) ldo:ents)
                       (cons (list k e) ldo:ents)
                     )
      )
    )
  )
  res
)

;;;  The text of the Content section for what a rule gives its level to (q: an item of
;;;  ldo:scan), a line per object type and layer:
(defun ldo:content (q)
  (if q
    (Agl:LM:lst->str
      (mapcar '(lambda (p) (strcat (caar p) " / " (cdar p) ": " (itoa (cdr p))))
              (vl-sort (caddr q)
                       '(lambda (a b)
                          (if (= (caar a) (caar b)) (< (strcase (cdar a)) (strcase (cdar b))) (< (caar a) (caar b)))
                        )
              )
      )
      "\n"
    )
    "No object of this drawing."
  )
)

;;;  The rows of the window with what the drawing has of each rule (columns 6 to 8), scan
;;;  being what ldo:scan found for them:
(defun ldo:winfill (rows prods scan / i)
  (setq i -1)
  (mapcar '(lambda (r / q)
             (setq i (1+ i)
                   q (assoc i scan)
             )
             (list (car r) (cadr r) (nth 2 r) (strcase (nth 3 r)) (nth 4 r) (nth 5 r)
                   (itoa (if q (cadr q) 0))
                   (ldo:winprd (nth 3 r) prods)
                   (ldo:content q)
                   (cond ((nth 9 r)) (""))
             )
           )
          rows
  )
)

;;;  The rows of the window of the preset i, each with its place in the file:
(defun ldo:winload (i / n)
  (setq ldo:pst i
        n       -1
        ldo:lst (mapcar '(lambda (r) (append r (list "0" "" "" (itoa (setq n (1+ n)))))) (cdr (nth i ldo:sets)))
        ldo:sel (if ldo:lst '(0))
  )
)

;;;  Keep the rules of the window in their preset, in the order of the file (a rule added
;;;  after them, in the order of the list):
(defun ldo:winstore (/ n prs)
  (setq n   -1
        prs (mapcar '(lambda (r) (cons (+ (* 10000 (if (= "" (nth 9 r)) 9999 (atoi (nth 9 r)))) (setq n (1+ n))) r)) ldo:lst)
        prs (vl-sort prs '(lambda (a b) (< (car a) (car b))))
  )
  (setq ldo:sets (Remote>>Agl:ListSubst ldo:sets ldo:pst (cons (car (nth ldo:pst ldo:sets)) (mapcar '(lambda (p) (ldo:six (cdr p))) prs))))
)

;;;  T when the row a comes before the row b in the list sorted by ldo:sort (index in
;;;  *ldo:sorts*). Level: highest first; Order: lowest first (the rule that wins first); Type:
;;;  in the order of *ldo:types*, then by level; Name: alphabetical. Ties keep the order of
;;;  the file:
(defun ldo:before (ra rb / la lb pa pb)
  (setq la (atoi (cadr ra))
        lb (atoi (cadr rb))
        pa (atoi (nth 5 ra))
        pb (atoi (nth 5 rb))
  )
  (cond
    ((and (= 1 ldo:sort) (/= pa pb)) (< pa pb))
    ((and (= 2 ldo:sort) (/= (ldo:type ra) (ldo:type rb))) (< (ldo:type ra) (ldo:type rb)))
    ((and (= 3 ldo:sort) (/= (strcase (car ra)) (strcase (car rb)))) (< (strcase (car ra)) (strcase (car rb))))
    ((and (member ldo:sort '(0 2)) (/= la lb)) (> la lb))
    ((< (if (= "" (nth 9 ra)) 9999 (atoi (nth 9 ra))) (if (= "" (nth 9 rb)) 9999 (atoi (nth 9 rb)))))
  )
)

;;;  Sort the rows of the window by ldo:sort, the rows selected selected again:
(defun ldo:winsort (/ i prs)
  (setq i   -1
        prs (mapcar '(lambda (r) (cons (member (setq i (1+ i)) ldo:sel) r)) ldo:lst)
        prs (vl-sort prs '(lambda (a b) (ldo:before (cdr a) (cdr b))))
        i   -1
        ldo:lst (mapcar 'cdr prs)
        ldo:sel (vl-remove nil (mapcar '(lambda (p) (setq i (1+ i)) (if (car p) i)) prs))
  )
)

;;;  Move up (dir -1) or down (dir 1) the rule selected, in the list sorted by Level (it trades
;;;  its level with the rule above or under it, up: a higher level) or by Order (its order, up:
;;;  a lower order, the rule wins first). When both have the same value, the rule moved
;;;  changes by one (the other one when it is at its limit). Returns the message, nil when it
;;;  moved:
(defun ldo:winmove (dir / p nb c step lo hi a b)
  (ldo:winsort)
  (cond
    ((not (member ldo:sort '(0 1))) "Sort by Level or Order to move a rule.")
    ((or (not ldo:sel) (cdr ldo:sel)) "Select one rule to move.")
    ((< (+ (setq p (car ldo:sel)) dir) 0) "The rule is at the top.")
    ((not (setq nb (nth (+ p dir) ldo:lst))) "The rule is at the bottom.")
    (t
     (if (= 0 ldo:sort)
       (setq c 1 step (- dir) lo -99 hi 99)
       (setq c 5 step dir lo 1 hi 999)
     )
     (setq a (atoi (nth c (nth p ldo:lst)))
           b (atoi (nth c nb))
     )
     (cond
       ((/= a b) (ldo:wincell p c b) (ldo:wincell (+ p dir) c a))
       ((<= lo (+ a step) hi) (ldo:wincell p c (+ a step)))
       ((<= lo (- b step) hi) (ldo:wincell (+ p dir) c (- b step)))
     )
     (ldo:winsort)
     nil
    )
  )
)

;;;  Store the whole number val in the cell c of the row j of the window:
(defun ldo:wincell (j c val)
  (setq ldo:lst (Remote>>Agl:ListSubst ldo:lst j (Remote>>Agl:ListSubst (nth j ldo:lst) c (itoa val))))
)

;;;  Why the rows of the window cannot be kept, with the row at fault: (msg . i), nil when they
;;;  can (the window checks the rule shown; the Lisp checks them all):
(defun ldo:problem (rows / i res)
  (setq i -1)
  (foreach r rows
    (setq i (1+ i))
    (if (not res)
      (setq res
             (cond
               ((= "" (vl-string-trim " \t" (car r))) (cons "A rule has no name." i))
               ((not (wcmatch (vl-string-left-trim "+" (vl-string-trim " " (cadr r))) "#,##,-#,-##"))
                (cons (strcat "The level of the rule " (car r) " must be a whole number from -99 to 99.") i)
               )
               ((not (Remote>>Agl:DrawOrderOrder-p (vl-string-left-trim "+" (vl-string-trim " " (nth 5 r)))))
                (cons (strcat "The order of the rule " (car r) " must be a whole number from 1 to 999.") i)
               )
             )
      )
    )
  )
  res
)

;;;  T when the presets or the preferred preset or the preset of the drawing changed since the
;;;  window opened:
(defun ldo:changed ()
  (or (not (equal ldo:sets ldo:sets0))
      (/= (strcase (cond (ldo:pref) (""))) (strcase (cond (ldo:pref0) (""))))
      (/= (strcase (cond (ldo:dwg) (""))) (strcase (cond (ldo:dwg0) (""))))
  )
)

;;;  Index in ldo:sets of the preset named nam (nil: none):
(defun ldo:nameidx (nam)
  (if nam (vl-position (strcase nam) (mapcar '(lambda (s) (strcase (car s))) ldo:sets)))
)

;;;  nam, followed by " 2", " 3"... when a preset already has it:
(defun ldo:unique (nam / i new)
  (setq i   1
        new nam
  )
  (while (ldo:nameidx new)
    (setq new (strcat nam " " (itoa (setq i (1+ i)))))
  )
  new
)

;;;  Why the preset name nam cannot be used, nil when it can (skip: index of the preset being
;;;  renamed, its own name allowed):
(defun ldo:nameerr (nam skip / n)
  (setq n -1)
  (cond
    ((= "" nam) "The preset name cannot be empty.")
    ((vl-some '(lambda (c) (vl-string-search c nam)) '("\\" "/" ":" "*" "?" "\"" "<" ">" "|"))
     "A preset name cannot contain \\ / : * ? \" < > |"
    )
    ((vl-some '(lambda (s) (and (/= skip (setq n (1+ n))) (= (strcase nam) (strcase (car s))))) ldo:sets)
     "Another preset already has this name."
    )
  )
)

;;;  Ask a preset name (Res\Agl-Name.xaml; ttl: title of the window, nam: the name proposed,
;;;  skip: see ldo:nameerr). A name refused shows the window again with why. Returns the name,
;;;  nil on Cancel:
(defun ldo:askname (ttl nam skip / res err)
  (while
    (and (setq res (Agl:WinShow "Agl-Name.xaml"
                                (list (cons "win/title" (strcat "AggioCad - " ttl))
                                      (cons "lbl" "Preset name")
                                      (cons "nam" nam)
                                      (cons "error" (cond (err) ("")))
                                )
                   )
         )
         (= 1 (car res))
         (setq nam (vl-string-trim " \t." (cond ((Agl:WinGet res "nam")) (""))))
         (setq err (ldo:nameerr nam skip))
    )
  )
  (if (and res (= 1 (car res)) (not err)) nam)
)

;;;  The values of the window:
(defun ldo:winvals (/ prods active oth defs)
  (setq prods   (ldo:winproducts)
        ;;  the default rules counted too (Restore Defaults), the objects of the rules shown
        ;;  kept to select them:
        defs    (cond
                  (ldo:defs)
                  ((setq defs     (mapcar '(lambda (r) (append r (list "0" "" "" ""))) (ldo:defaults))
                         ldo:defs (ldo:winfill defs prods (ldo:scan defs))
                   )
                  )
                )
        ldo:found (ldo:scan ldo:lst)
        ldo:lst (ldo:winfill ldo:lst prods ldo:found)
        active  (cond (ldo:dwg) (ldo:pref))
        oth     (assoc -1 ldo:found)
  )
  (append
    (list (cons "rules/rows" ldo:lst)
          (list "rules/new" (list "New rule" "1" "*-Name,*-Name-*" "" "" (ldo:nextorder) "0" "Any object" "" ""))
          (cons "rules/defs" defs)
          (cons "rules.sel" (Agl:LM:lst->str (mapcar 'itoa ldo:sel) " "))
          (cons "prd/list" (mapcar 'car prods))
          (cons "obj/list" (apply 'append (mapcar '(lambda (p) (mapcar 'car (cdr p))) prods)))
          (cons "obj/vals" (apply 'append (mapcar '(lambda (p) (mapcar 'cdr (cdr p))) prods)))
          (cons "obj/by" (apply 'append (mapcar '(lambda (p) (mapcar '(lambda (x) (car p)) (cdr p))) prods)))
          (cons "pst/list"
                (mapcar '(lambda (s) (strcat (car s) (if (= (strcase (car s)) (strcase (cond (active) ("")))) "   (active)" "")))
                        ldo:sets
                )
          )
          (cons "pst" (itoa ldo:pst))
          (cons "pdf/list" (mapcar 'car ldo:sets))
          (cons "pdf" (itoa (cond ((ldo:nameidx ldo:pref)) (0))))
          (cons "pdw/list" (cons (strcat "Preferred preset (" (cond (ldo:pref) ("none")) ")") (mapcar 'car ldo:sets)))
          (cons "pdw" (itoa (if (ldo:nameidx ldo:dwg) (1+ (ldo:nameidx ldo:dwg)) 0)))
          (cons "srt/list" *ldo:sorts*)
          (cons "srt" (itoa ldo:sort))
          (cons "oth" (strcat (itoa (if oth (cadr oth) 0)) " object(s) match no rule: they stay at level 0."))
          (cons "aut" (if (Remote>>Agl:DrawOrderAuto-p) "1" "0"))
          (cons "msg" (cond (ldo:msg) ("")))
          (cons "error" (cond (ldo:err) ("")))
    )
    (Agl:WinOff "pdl" (not (cdr ldo:sets)))
    (Agl:WinOff "unm" (not oth))
  )
)

;;;  Order of a new rule: 10 after the highest order of the rules (999 at most):
(defun ldo:nextorder ()
  (itoa (min 999 (+ 10 (apply 'max (cons 0 (mapcar '(lambda (r) (atoi (nth 5 r))) ldo:lst))))))
)

;;;  The objects of the rows k (indexes in ldo:lst, -1 the objects no rule matches) counted
;;;  last:
(defun ldo:entsof (ks)
  (apply 'append (mapcar '(lambda (k) (cdr (assoc k ldo:ents))) ks))
)

;;;  Select the objects of the list of enames lst and zoom on them, in the current space
;;;  when it has some of them, else in the layout that has the most (made current):
(defun ldo:zoomto (lst / doc prs tabs tab best ss)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  ;;  prs: ((layout . ename) ...) of the objects not erased since, tabs: ((layout . count) ...):
  (foreach e lst
    (if (entget e)
      (setq tab  (cdr (assoc 410 (entget e)))
            prs  (cons (cons tab e) prs)
            tabs (if (assoc tab tabs)
                   (subst (cons tab (1+ (cdr (assoc tab tabs)))) (assoc tab tabs) tabs)
                   (cons (cons tab 1) tabs)
                 )
      )
    )
  )
  (if tabs
    (progn
      (setq best (car tabs))
      (foreach p tabs (if (> (cdr p) (cdr best)) (setq best p)))
      (setq tab (if (assoc (getvar "CTAB") tabs) (getvar "CTAB") (car best))
            ss  (ssadd)
      )
      (if (/= tab (getvar "CTAB")) (setvar "CTAB" tab))
      (if (and (/= "Model" tab) (= :vlax-true (vla-get-MSpace doc))) (vla-put-MSpace doc :vlax-false))
      (foreach p prs (if (= tab (car p)) (ssadd (cdr p) ss)))
      (command "_.ZOOM" "_Object" ss "")
      (sssetfirst nil ss)
      (princ (strcat "\n"
                     (itoa (sslength ss))
                     " object(s) selected in "
                     tab
                     "."
                     (if (< (sslength ss) (length prs))
                       (strcat " " (itoa (- (length prs) (sslength ss))) " more in other layouts.")
                       ""
                     )
             )
      )
    )
    (princ "\nNo object to select (erased since?).")
  )
)

;;-------------------------=={ Commands }==------------------------;;

;;; Draw Order
;;; Edits the draw order levels of the Dynalisp layers (annotation on top, hatches at the bottom), chooses the preferred and drawing presets and restacks the drawing.
(defun c:Agl-DrawOrder (/ ldo:sets ldo:sets0 ldo:old ldo:pst ldo:lst ldo:sel ldo:sort ldo:pref ldo:dwg ldo:pref0 ldo:dwg0
                        ldo:ren ldo:found ldo:ents ldo:defs ldo:dwgtypes ldo:regen ldo:msg ldo:err ldo:zoom res sta out
                        save err nam i x
                       )
  (setq ldo:sets  (mapcar '(lambda (s) (cons (car s) (ldo:norm (cdr s)))) (ldo:presets))
        ldo:sets0 ldo:sets
        ldo:old   (Remote>>Agl:DrawOrderPresets)
        ldo:pref  (Remote>>Agl:DrawOrderPresetDefault)
        ldo:dwg   (Remote>>Agl:DrawOrderPresetDwg)
        ldo:pref0 ldo:pref
        ldo:dwg0  ldo:dwg
        ldo:sort  0
  )
  (ldo:winload (cond ((ldo:nameidx (cond (ldo:dwg) (ldo:pref)))) (0)))
  (ldo:winsort)
  ;;  OK (1) saves; every other button closes the window: the Lisp does what it asks and
  ;;  shows it again, but Select and Zoom (17) and Select Unmatched (20), which select once it
  ;;  is closed:
  (while
    (progn
      (setq res     (Agl:WinShow "Agl-DrawOrder.xaml" (ldo:winvals))
            sta     (car res)
            ldo:msg nil
            ldo:err nil
      )
      (if res
        (progn
          ;;  Auto draw order is a setting of its own, kept as soon as it changes:
          (if (/= (Agl:WinOn-p res "aut") (and (Remote>>Agl:DrawOrderAuto-p) t))
            (Remote>>Agl:DrawOrderAutoSet (Agl:WinOn-p res "aut"))
          )
          (setq ldo:lst  (cond ((Agl:WinGet res "rules/rows")) (ldo:lst))
                ldo:sel  (read (strcat "(" (cond ((Agl:WinGet res "rules.sel")) ("")) ")"))
                ldo:pref (car (nth (Agl:WinIdx res "pdf") ldo:sets))
                ldo:dwg  (if (< 0 (setq i (Agl:WinIdx res "pdw"))) (car (nth (1- i) ldo:sets)))
          )
        )
      )
      (cond
        ((not res) (setq out t))
        ;;  The rows must be valid before they are kept (another preset, OK, Apply...):
        ((and (member sta '(1 10 11 12 17 19)) (setq x (ldo:problem ldo:lst)))
         (setq ldo:err (car x)
               ldo:sel (list (cdr x))
         )
        )
        ((= 1 sta) (ldo:winstore) (setq save t out t))
        ((= 0 sta)
         (ldo:winstore)
         (if (or (not (ldo:changed))
                 (Agl:Ask '("The changes made to the draw order presets are not saved.") "Close without saving" "Back")
             )
           (setq out t)
         )
        )
        ((= 10 sta)
         (ldo:winstore)
         (ldo:winload (Agl:WinIdx res "pst"))
         (ldo:winsort)
        )
        ((= 11 sta)
         (ldo:winstore)
         (if (setq nam (ldo:askname "New Preset" (ldo:unique (strcat (car (nth ldo:pst ldo:sets)) " copy")) nil))
           (progn
             (setq ldo:sets (append ldo:sets (list (cons nam (cdr (nth ldo:pst ldo:sets))))))
             (ldo:winload (1- (length ldo:sets)))
             (ldo:winsort)
           )
         )
        )
        ((= 12 sta)
         (ldo:winstore)
         (setq x (car (nth ldo:pst ldo:sets)))
         (if (setq nam (ldo:askname "Rename Preset" x ldo:pst))
           (progn
             (if (= (strcase x) (strcase (cond (ldo:pref) ("")))) (setq ldo:pref nam))
             (if (= (strcase x) (strcase (cond (ldo:dwg) ("")))) (setq ldo:dwg nam))
             (setq ldo:sets (Remote>>Agl:ListSubst ldo:sets ldo:pst (cons nam (cdr (nth ldo:pst ldo:sets))))
                   ldo:ren  (cons (cons x nam) ldo:ren)
             )
           )
         )
        )
        ;;  Delete the preset shown (Cancel brings it back; the last one cannot be deleted): the
        ;;  drawing using it uses the preferred preset, a preferred preset deleted becomes the
        ;;  first one left:
        ((= 13 sta)
         (if (cdr ldo:sets)
           (progn
             (setq x        (strcase (car (nth ldo:pst ldo:sets)))
                   ldo:sets (Remote>>Agl:ListRemove ldo:sets ldo:pst)
             )
             (if (= x (strcase (cond (ldo:dwg) ("")))) (setq ldo:dwg nil))
             (if (= x (strcase (cond (ldo:pref) ("")))) (setq ldo:pref (car (car ldo:sets))))
             (ldo:winload (max 0 (1- ldo:pst)))
             (ldo:winsort)
           )
         )
        )
        ((= 14 sta)
         (setq ldo:sort (Agl:WinIdx res "srt"))
         (ldo:winsort)
        )
        ((member sta '(15 16)) (setq ldo:err (ldo:winmove (if (= 15 sta) -1 1))))
        ;;  Select and Zoom (the objects of the rules selected) and Select Unmatched: the window
        ;;  closes to select them, its changes saved or not:
        ((member sta '(17 20))
         (ldo:winstore)
         (setq ldo:zoom (ldo:entsof (if (= 17 sta) ldo:sel '(-1)))
               out      t
               save     (and (ldo:changed)
                             (Agl:Ask (list (strcat "The window closes to select " (itoa (length ldo:zoom)) " object(s).")
                                            "Save the changes made to the draw order presets first?"
                                      )
                                      "Save"
                                      "Don't save"
                             )
                        )
         )
        )
        ;;  Restack the drawing with the rules of the window (OK saves them):
        ((= 19 sta)
         (setq ldo:msg (strcat (ldo:apply (Remote>>Agl:DrawOrderParse (mapcar 'ldo:six ldo:lst))) " OK saves the rules."))
        )
      )
      (not out)
    )
  )
  (if ldo:regen (vla-Regen (vla-get-ActiveDocument (vlax-get-acad-object)) acAllViewports))
  ;;  OK, or Save before selecting: every preset is saved, then the preferred preset (user
  ;;  setting, every drawing) and the preset of the drawing (nil: it uses the preferred one)
  ;;  when they were changed:
  (if save
    (progn
      (setq err (ldo:save ldo:sets ldo:old))
      (foreach r (reverse ldo:ren) (Remote>>Agl:DrawOrderPresetRenamed (car r) (cdr r)))
      (if (/= (strcase (cond (ldo:pref) (""))) (strcase (cond (ldo:pref0) (""))))
        (Remote>>Agl:DrawOrderPresetDefaultSet ldo:pref)
      )
      (if (/= (strcase (cond (ldo:dwg) (""))) (strcase (cond (ldo:dwg0) (""))))
        (Remote>>Agl:DrawOrderPresetSet ldo:dwg)
      )
      (if err
        (alert (strcat "Error: these draw order presets could not be saved (is the file open in Excel?):\n"
                       (Agl:LM:lst->str err "\n")
                       "\n\nFolder: "
                       (Remote>>Agl:DrawOrderDir)
               )
        )
        (princ (strcat "\nDraw order presets saved. Active preset: "
                       (cond ((Remote>>Agl:DrawOrderPreset)) ("none"))
                       (if (Remote>>Agl:DrawOrderPresetDwg)
                         " (saved in this drawing)"
                         " (your preferred preset)"
                       )
                       ". DO-APPLY restacks the drawing with it."
               )
        )
      )
    )
  )
  (if (member sta '(17 20)) (ldo:zoomto ldo:zoom))
  (princ)
)

;;; Draw Order Apply
;;; Restacks model space, every layout and every block definition by level with the active preset: annotation on top, hatches and backgrounds at the bottom.
(defun c:Pst-DrawOrderApply (/ ldo:regen)
  (princ (strcat "\n" (ldo:apply nil) " Preset: " (cond ((Remote>>Agl:DrawOrderPreset)) ("default rules")) "."))
  (princ)
)

;;; Draw Order Auto Toggle
;;; Turns auto draw order on or off: the objects created by a command are put in their level when it ends.
(defun c:Pst-DrawOrderAutoToggle ()
  (Remote>>Agl:DrawOrderAutoSet (not (Remote>>Agl:DrawOrderAuto-p)))
  (princ)
)

;;;  Draw order table of model space (ACAD_SORTENTS), nil when it has none:
(defun ldo:sortents (/ s)
  (if
    (not
      (vl-catch-all-error-p
        (setq s (vl-catch-all-apply 'vla-Item
                                    (list (vla-GetExtensionDictionary
                                            (vla-get-ModelSpace (vla-get-ActiveDocument (vlax-get-acad-object)))
                                          )
                                          "ACAD_SORTENTS"
                                    )
                )
        )
      )
    )
    s
  )
)

;;; Draw Order Count
;;; Counts the entries of the model space draw order table against the objects of model space.
(defun c:Pst-DrawOrderCount (/ s n)
  (if (setq s (ldo:sortents))
    (progn
      (setq n 0)
      (foreach p (entget (vlax-vla-object->ename s)) (if (= 331 (car p)) (setq n (1+ n))))
      (princ (strcat "\nDraw order entries: "
                     (itoa n)
                     " / objects in model space: "
                     (itoa (vla-get-Count (vla-get-ModelSpace (vla-get-ActiveDocument (vlax-get-acad-object)))))
             )
      )
    )
    (princ "\nNo draw order table in model space.")
  )
  (princ)
)

;;; Draw Order Reset
;;; Deletes the model space draw order table: the objects go back to their creation order (U undoes it).
(defun c:Pst-DrawOrderReset (/ doc s)
  (if (setq s (ldo:sortents))
    (progn
      (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
      (vla-StartUndoMark doc)
      (vla-Delete s)
      (vla-EndUndoMark doc)
      (vla-Regen doc acAllViewports)
      (princ "\nModel space draw order table deleted: the objects are in their creation order.")
    )
    (princ "\nNo draw order table in model space.")
  )
  (princ)
)

;;; Draw Order Rebuild
;;; Deletes the draw order tables of model space, the layouts and the block definitions, then restacks them by level from scratch to keep panning fast.
(defun c:Pst-DrawOrderRebuild (/ doc n)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (vla-StartUndoMark doc)
  (setq n (vl-catch-all-apply 'Remote>>Agl:DrawOrderRebuild '(nil nil)))
  (vla-EndUndoMark doc)
  (if (vl-catch-all-error-p n)
    (princ (strcat "\n--> Draw order not rebuilt: " (vl-catch-all-error-message n)))
    (progn
      (vl-catch-all-apply 'vla-Regen (list doc acAllViewports))
      (princ (strcat "\nDraw order rebuilt: " (itoa n) " object(s) restacked from their creation order (U undoes it)."))
    )
  )
  (princ)
)

(princ)
