;; QuickDraw - Draw closed outlines with AutoCAD tools and fill them with predefined hatches and layers
;; Copyright (C) 2023  Samuel Martineau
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

;;-------------------------=={ Functions }==------------------------;;

;;  Ways to make the outline of the hatch: (method label keyword), the list of the materials
;;  (*mt:methods* in Remote\Agl-Materials.lsp). The method is a behavior of the preset
;;  (Material behaviors box of the Quick Draw window), with the width and justification of
;;  Linear and the sides of Polygon (see Agl:QuickDrawRun). No method: asked when drawn:
(setq *qd:modes*   *mt:methods*
      ;;  Linear: where the line drawn is in its band: (justify label)
      *qd:justify* *mt:justify*
)

;;;  Main entities created after the entity mark (nil: from the start of the drawing):
(defun Agl:QuickDrawAfter (mark / lst)
  (while (setq mark (if mark (entnext mark) (entnext)))
    (if
      (and (entget mark)
           (not (member (cdr (assoc 0 (entget mark))) '("ATTRIB" "VERTEX" "SEQEND")))
      )
      (setq lst (cons mark lst))
    )
  )
  (reverse lst)
)

;;;  Run a drawing command and let the user finish it, returns the entities it created:
(defun Agl:QuickDrawDraw (cmd / mark)
  (setq mark (entlast))
  (apply 'command cmd)
  (while (= 1 (logand 1 (getvar "CMDACTIVE"))) (command pause))
  (Agl:QuickDrawAfter mark)
)

;;;  Selection set -> list of enames:
(defun Agl:QuickDrawSsList (ss / i lst)
  (if ss (repeat (setq i (sslength ss)) (setq lst (cons (ssname ss (setq i (1- i))) lst))))
  lst
)

;;;  Ask the method of a preset that has none, the last one given by default (saved with setenv):
(defun Agl:QuickDrawAsk (/ def kw)
  (setq def (cond
              ((assoc (getenv "DynalispQuickDrawMode") *qd:modes*) (getenv "DynalispQuickDrawMode"))
              ("Polyline")
            )
  )
  (initget (Agl:LM:lst->str (mapcar 'caddr *qd:modes*) " "))
  (if (setq kw (getkword (strcat "\nDraw with ["
                                 (Agl:LM:lst->str (mapcar 'caddr *qd:modes*) "/")
                                 "] <"
                                 def
                                 ">: "
                         )
               )
      )
    (setq def (car (vl-some '(lambda (x) (if (= (strcase kw) (strcase (car x))) x)) *qd:modes*)))
  )
  (setenv "DynalispQuickDrawMode" def)
  def
)

;;;  Shrinkwrap gap tolerance of the material mat: 0.0 when its gap override is off (the gap
;;;  step of Agl-Settings is tried when no outline is found), else its gap of the drawing units
;;;  (MEASUREMENT: imperial, metric), nil when that gap is empty (asked at every Shrinkwrap):
(defun Agl:QuickDrawGap (mat / v)
  (cond
    ((/= "1" (nth 44 mat)) 0.0)
    ;;  One gap, in drawing units (the metric gap of an older file: see Remote>>Agl:MaterialFix):
    ((and (setq v (distof (cond ((nth 43 mat)) ("")) 2)) (<= 0 v)) v)
  )
)

;;;  Ask the gap tolerance (0 by default; larger gaps tried when no outline is found):
(defun Agl:QuickDrawGapAsk ()
  (initget 4)
  (cond
    ((getdist "\nGap tolerance, objects closer than it are joined (0: exact, larger ones tried if needed) <0>: "))
    (0.0)
  )
)

;;; Make the outlines to hatch with the method mode: an AutoCAD drawing command (Rectangle,
;;; Circle, Polygon of sides sides, Ellipse...), BOUNDARY on picked points, or Shrinkwrap with
;;; the gap tolerance gap (nil: asked). Returns the enames of the outlines.
(defun Agl:QuickDrawOutlines (mode sides gap)
  (cond
    ((= "Rectangle" mode) (Agl:QuickDrawDraw '("_.rectang")))
    ((= "Circle" mode) (Agl:QuickDrawDraw '("_.circle")))
    ((= "Polygon" mode) (Agl:QuickDrawDraw (if (/= "" sides) (list "_.polygon" sides) '("_.polygon"))))
    ((= "Ellipse" mode) (Agl:QuickDrawDraw '("_.ellipse")))
    ;;  BOUNDARY: one polyline per pick (plus its islands), with the island detection set by the user:
    ((= "Pick" mode) (Agl:QuickDrawDraw '("_.-boundary" "_a" "_o" "_p" "")))
    ;;  gap: the gap tolerance (a number, nil: asked now, see Agl:QuickDrawGap):
    ((= "Shrinkwrap" mode)
     (princ "\nSelect the objects to shrinkwrap:")
     (Agl:QuickDrawSsList
       (Remote>>Agl:ShrinkwrapGap
         (cond
           ((ssget '((-4 . "<NOT") (0 . "POINT,XLINE,RAY,VIEWPORT") (-4 . "NOT>"))))
           ((ssadd))
         )
         (cond (gap) ((Agl:QuickDrawGapAsk)))
       )
     )
    )
    ((= "Select" mode)
     (princ "\nSelect the closed objects to hatch:")
     (Agl:QuickDrawSsList (ssget '((0 . "LWPOLYLINE,POLYLINE,CIRCLE,ELLIPSE,SPLINE"))))
    )
    ((Agl:QuickDrawDraw '("_.pline")))
  )
)

;;-------------------------=={ Linear }==------------------------;;

;;  Linear draws a line (one or more segments) and makes a band of a width along it: the line
;;  is its center, its left border or its right border (looking from the start point). Each
;;  segment is a closed outline (mitered with the next one) with its own hatch, turned by the
;;  angle of the segment, so the hatch follows the line.

;;;  Point without its Z, vector of unit length:
(defun Agl:QuickDraw2d (p) (list (car p) (cadr p)))
;;; Return the vector v made one unit long.
(defun Agl:QuickDrawUnit (v / l)
  (setq l (distance '(0.0 0.0) v))
  (mapcar '(lambda (x) (/ x l)) v)
)

;;;  Distances of the left and right borders of a band of width w to the line (positive: on
;;;  its left), the line drawn from jus (see *qd:justify*):
(defun Agl:QuickDrawSides (w jus)
  (cond
    ((= "Left" jus) (list 0.0 (- w)))
    ((= "Right" jus) (list w 0.0))
    ((list (/ w 2.0) (/ w -2.0)))
  )
)

;;;  Show the line pts and the border of its band while it is drawn (temporary vectors), with
;;;  its ends, corners and joints (an assembly: the joins of its layers and its Line layers):
(defun Agl:QuickDrawPreview (pts w jus / pp opt)
  (redraw)
  (if (cdr pts)
    (progn
      (setq pp  (mapcar 'Agl:QuickDraw2d pts)
            opt (cond (qd:opt) ((Agl:QuickDrawBandDefaults)))
      )
      (mapcar '(lambda (a b) (grdraw a b -1 1)) pp (cdr pp))
      (Agl:QuickDrawGrBand pp nil w jus opt)
    )
  )
)

;;;  Preview of the band of the line pp (closed: the last point joins the first), width w,
;;;  justification jus (Center, Left, Right), options opt: its border and its joints when
;;;  they are drawn; an assembly (qd:layers), the joins of its layers and its Line layers too:
(defun Agl:QuickDrawGrBand (pp closed w jus opt / g)
  (if qd:layers
    (progn
      (setq g (car (Agl:QuickDrawLayersBand pp closed jus opt)))
      (foreach b (append (cadr g) (cadddr g)) (Agl:QdGrPath (car b) (cadr b)))
      (foreach j (caddr g) (grdraw (car j) (cadr j) -1 0))
    )
    (Agl:QdGrBand (Agl:QdBand pp closed w jus opt) opt)
  )
)

;;;  The side of the band picked last with Edge ("Left": the line is its left border, the band
;;;  on its right; "Right": the other way), the band on the left of the line by default:
(defun Agl:QuickDrawLastSide ()
  (if (member (getenv "DynalispQuickDrawSide") '("Left" "Right")) (getenv "DynalispQuickDrawSide") "Right")
)

;;;  Edge: the side of the band of the line pp (2D UCS points) drawn by Linear, width w, picked
;;;  as Offset does: the band is previewed on the side of the cursor while it moves (see
;;;  Agl:QuickDrawSidePreview); a click picks that side, Enter, Space or a right click the side
;;;  of the cursor, C (Center) centers the band on the line. Returns the justification of the
;;;  band: "Left" or "Right" (see Agl:QuickDrawSideJus), "Center"; the side is remembered:
(defun Agl:QuickDrawAskSidePts (pp w / g pos res done)
  (princ "\nSide of the band: pick a point on its side or [Center] <side of the cursor>: ")
  (Agl:QuickDrawPreview pp w (Agl:QuickDrawLastSide))
  (while (not done)
    (setq g (grread t 15 0))
    (cond
      ((= 5 (car g)) (setq pos (cadr g)) (Agl:QuickDrawSidePreview nil (list pp nil) nil w pos))
      ((= 3 (car g)) (setq res (Agl:QuickDrawSideJus pp nil (cadr g)) done t))
      ((and (= 2 (car g)) (member (cadr g) '(67 99))) (setq res "Center" done t))
      ((or (and (= 2 (car g)) (member (cadr g) '(13 32))) (member (car g) '(11 25)))
       (setq res  (if pos (Agl:QuickDrawSideJus pp nil pos) (Agl:QuickDrawLastSide))
             done t
       )
      )
    )
  )
  (redraw)
  (if (/= "Center" res) (setenv "DynalispQuickDrawSide" res))
  res
)

;;;  Ask a width among the widths lst (numbers): one of them, or any other one typed. Enter
;;;  keeps the default: the last width used when it is one of them, else the first:
(defun Agl:QuickDrawAskWidth (lst / txt last def res)
  (setq txt  (mapcar '(lambda (v) (rtos v 2 (if (equal v (fix v) 1e-9) 0 4))) lst)
        last (distof (cond ((getenv "DynalispQuickDrawWidth")) ("")) 2)
        def  (cond ((and last (vl-some '(lambda (v) (equal v last 1e-9)) lst)) last) ((car lst)))
  )
  (initget 6 (Agl:LM:lst->str txt " "))
  (setq res (getdist (strcat "\nWidth [" (Agl:LM:lst->str txt "/") "] <" (rtos def) ">: ")))
  (cond
    ((numberp res) res)
    ((= 'STR (type res)) (distof res 2))
    (def)
  )
)

;;;  Draw a Linear band: the width wid and the justification jus of the material (wid "": the
;;;  last width used, asked when there is none; several widths divided by commas: asked among
;;;  them; an assembly: the width of its layers; jus "Ask": asked first, the last one given by
;;;  default), both can be changed at the first prompt for this band only. Center: the line
;;;  is the center of the band; Edge: one of its borders, the band on the side picked once
;;;  the line is drawn, as Offset (see Agl:QuickDrawAskSidePts), shown meanwhile on the side
;;;  picked last. off and aln: the offsets of the hatch origin across the line and along it,
;;;  from the start of each segment; sf: the width factor when the hatch scale is the width x
;;;  sf (the offsets are then in pattern units, multiplied by that scale, so they follow the
;;;  width), else nil.
;;;  Returns ((outline angle origin) ...): one closed outline per segment, the angle of the
;;;  segment in degrees and the hatch origin on the line (WCS), nil when no line was drawn.
;;;  Sets qd:width (local of Agl:QuickDraw) to the width drawn:
(defun Agl:QuickDrawLinear (wid jus off aln sf / w wj p q pts)
  ;;  An assembly: the width of its layers (see Agl:QuickDrawLayersGet):
  (setq wj  (Agl:QuickDrawWidthJus (if qd:layers (rtos (Agl:QuickDrawLayersWidth qd:layers) 2 8) wid) jus)
        w   (car wj)
        jus (cadr wj)
  )
  ;;  Start point, or a width / justification / ends / corners for this band (an assembly:
  ;;  its layers flipped in place of the width):
  (if (not qd:opt) (setq qd:opt (Agl:QuickDrawBandDefaults)))
  (while (and w (not p))
    (initget (if qd:layers "Justification Flip Ends Corners" "Width Justification Ends Corners"))
    (setq p (getpoint (strcat (if qd:layers
                                "\nStart point or [Justification/Flip/Ends/Corners] <assembly "
                                "\nStart point or [Width/Justification/Ends/Corners] <width "
                              )
                              (rtos w)
                              ", "
                              jus
                              ", "
                              (car qd:opt)
                              ", "
                              (nth 3 qd:opt)
                              ">: "
                      )
            )
    )
    (cond
      ((= "Ends" p) (Agl:QuickDrawAskEnds) (setq p nil))
      ((= "Corners" p) (Agl:QuickDrawAskCorners) (setq p nil))
      ((= "Flip" p)
       (setq qd:layers (reverse qd:layers)
             p         nil
       )
       (princ (strcat "\nLayers flipped: " (Agl:QuickDrawLayerName (car qd:layers)) " first."))
      )
      ((= "Width" p)
       (initget 6)
       (if (setq q (getdist (strcat "\nWidth <" (rtos w) ">: ")))
         (progn (setq w q) (setenv "DynalispQuickDrawWidth" (rtos w 2 8)))
       )
       (setq p nil)
      )
      ((= "Justification" p)
       (setq jus (Agl:QuickDrawAskJus jus))
       (setq p nil)
      )
      ((null p) (setq w nil))
    )
  )
  ;;  The points of the line, shown with the band while they are picked (Edge: on the side
  ;;  picked last):
  (if p
    (progn
      (setq pts (list p))
      (while
        (progn
          (initget "Undo")
          (setq q (getpoint (last pts) (if (cdr pts) "\nNext point or [Undo] <done>: " "\nNext point: ")))
        )
        (cond
          ((= "Undo" q) (if (cdr pts) (setq pts (reverse (cdr (reverse pts))))))
          ((< 1e-8 (distance (Agl:QuickDraw2d q) (Agl:QuickDraw2d (last pts)))) (setq pts (append pts (list q))))
        )
        (Agl:QuickDrawPreview pts w (if (= "Edge" jus) (Agl:QuickDrawLastSide) jus))
      )
      (redraw)
    )
  )
  ;;  Edge: the side of the band, picked now:
  (if (and (= "Edge" jus) (cdr pts)) (setq jus (Agl:QuickDrawAskSidePts (mapcar 'Agl:QuickDraw2d pts) w)))
  ;;  One closed outline per segment (see Agl:QuickDrawSegs):
  (setq qd:width w)
  (if (and sf w)
    (setq off (* off w sf)
          aln (* aln w sf)
    )
  )
  (if (cdr pts)
    (Agl:QuickDrawSegs (mapcar 'Agl:QuickDraw2d pts) nil w jus off aln (cond ((caddr (car pts))) (0.0)))
  )
)

;;;  The justifications the line of the band can be given when it is drawn: Center, Edge, and
;;;  Structural (the keyword Bearing: Load-bearing layers) for an assembly with a load-bearing
;;;  layer (qd:layers, see Agl:QuickDrawLayersCore):
(defun Agl:QuickDrawJusKeys ()
  (append '("Center" "Edge") (if (Agl:QuickDrawLayersCore qd:layers) '("Structural")))
)

;;;  Ask the justification of the band, jus by default (see Agl:QuickDrawJusKeys; Structural
;;;  asked as Bearing):
(defun Agl:QuickDrawAskJus (jus / ks kw q)
  (setq ks (Agl:QuickDrawJusKeys))
  (if (not (member jus ks)) (setq jus "Center"))
  (setq kw (subst "Bearing" "Structural" ks))
  (initget (Agl:LM:lst->str kw " "))
  (setq q (getkword (strcat "\nLine on the [" (Agl:LM:lst->str kw "/") "] <" (if (= "Structural" jus) "Bearing" jus) ">: ")))
  (cond ((= "Bearing" q) "Structural") (q) (jus))
)

;;;  The line of an assembly on its load-bearing layers (Load-bearing layers, the key
;;;  Structural of *mt:justify*): the distance from the line to the left border of the band of
;;;  the layers lay (see Agl:QuickDrawLayersGet), the line in the middle of the load-bearing
;;;  layers together, from the border of the first one to the far border of the last one; nil
;;;  without one:
(defun Agl:QuickDrawLayersCore (lay / d a b)
  (setq d 0.0)
  (foreach l lay
    (if (and (= "P" (car l)) (nth 8 l))
      (setq a (cond (a) (d))
            b (+ d (cadr l))
      )
    )
    (setq d (+ d (cadr l)))
  )
  (if a (/ (+ a b) 2.0))
)

;;;  The width and the justification of a band (Linear, Offset): the width wid and the
;;;  justification jus of the material (wid "": the last width used, asked when there is none;
;;;  several widths divided by commas: asked among them; jus "Ask": asked, the last one given
;;;  by default; Left and Right of an older preset: Edge). Returns (width justify), width nil
;;;  when none was given:
(defun Agl:QuickDrawWidthJus (wid jus / ws w q)
  (setq ws (Remote>>Agl:MaterialWidths wid)
        w  (cond
             ((cdr ws) (Agl:QuickDrawAskWidth ws))
             ((car ws))
             ((distof (cond ((getenv "DynalispQuickDrawWidth")) ("")) 2))
           )
  )
  (if (cdr ws) (setenv "DynalispQuickDrawWidth" (rtos w 2 8)))
  (if (member jus '("Left" "Right")) (setq jus "Edge"))
  (if (not (assoc jus *qd:justify*)) (setq jus "Center"))
  ;;  Load-bearing layers: an assembly with one at least (else Center, said):
  (if (and (= "Structural" jus) (not (Agl:QuickDrawLayersCore qd:layers)))
    (progn (princ "\n--> No load-bearing layer in this assembly: the line is on its center.") (setq jus "Center"))
  )
  ;;  Ask when drawn: the last justification given by default (saved with setenv):
  (if (= "Ask" jus)
    (progn
      (setq jus (getenv "DynalispQuickDrawJustify"))
      (if (not (member jus (Agl:QuickDrawJusKeys))) (setq jus "Center"))
      (setq jus (Agl:QuickDrawAskJus jus))
      (setenv "DynalispQuickDrawJustify" jus)
    )
  )
  (if (not w)
    (progn
      (initget 6)
      (if (setq w (getdist "\nWidth of the band: ")) (setenv "DynalispQuickDrawWidth" (rtos w 2 8)))
    )
  )
  (list w jus)
)

;;;  The outlines of the band of the line pp (2D UCS points; closed: the last point joins the
;;;  first), width w, justification jus, the hatch origin moved by off across the line and aln
;;;  along it, at the elevation z: those of the assembly qd:layers when it has one (see
;;;  Agl:QuickDrawLayersSegs), else of one band (see Agl:QuickDrawBandSegs):
(defun Agl:QuickDrawSegs (pp closed w jus off aln z)
  (if qd:layers
    (Agl:QuickDrawLayersSegs pp closed jus z)
    (Agl:QuickDrawBandSegs pp closed w jus off aln z)
  )
)

;;;  One band: ((outlines angle origin temp fixed) ...), an outline per segment (or the
;;;  outline of the whole band, see below); temp: hatched as without border (its border made
;;;  apart, see Agl:QuickDrawBorderMake), fixed: from the drawing origin:
(defun Agl:QuickDrawBandSegs (pp closed w jus off aln z / opt g opn sep line apart d res)
  (setq opt   (cond (qd:opt) ((Agl:QuickDrawBandDefaults)))
        g     (Agl:QdBand pp closed w jus opt)
        opn   (and (not closed) (= "Open" (car opt)))
        sep   (= "Interrupted" (nth 6 opt))
        line  (= "Line" (nth 7 opt))
        ;;  The border drawn apart from the outlines hatched: the ends open, or one border
        ;;  around hatches that each follow their segment:
        apart (or opn (and (not sep) line))
        d     (* (if (= "Left" jus) -1.0 1.0) off)
  )
  (setq res
         (if (or sep line)
           ;;  An outline per segment: its angle and its origin on the line (following the
           ;;  line), else the angle of the material and the drawing origin:
           (mapcar
             '(lambda (pc / a b u)
                (setq a (nth (cadr pc) pp)
                      b (nth (rem (1+ (cadr pc)) (length pp)) pp)
                      u (Agl:QuickDrawUnit (Agl:QdSub b a))
                )
                (list (Agl:QdPline (car pc) T z)
                      (if line (/ (* 180.0 (angle a b)) pi) 0.0)
                      (if line
                        (trans (list (+ (car a) (* aln (car u)) (- (* d (cadr u))))
                                     (+ (cadr a) (* aln (cadr u)) (* d (car u)))
                                     z
                               )
                               1
                               0
                        )
                        '(0.0 0.0 0.0)
                      )
                      apart
                      (not line)
                )
              )
             (car g)
           )
           ;;  Uninterrupted from the drawing origin: one outline for the whole band (two
           ;;  around a closed line), the angle of the material:
           (list (list (mapcar '(lambda (x) (Agl:QdPline x T z)) (cadr g)) 0.0 '(0.0 0.0 0.0) apart T))
         )
  )
  ;;  The border drawn apart, after the hatches (see Agl:QuickDrawBorderMake): the border of
  ;;  the band, and its joints when they are drawn:
  (if apart
    (setq qd:borders (append qd:borders
                             (mapcar '(lambda (x) (list (car x) (cadr x) z)) (caddr g))
                             (if sep
                               (mapcar '(lambda (j) (list (list (cons (car j) 0.0) (cons (cadr j) 0.0)) nil z)) (cadddr g))
                             )
                     )
    )
  )
  res
)

;;-------------------------=={ Ends and corners }==------------------------;;

;;  The bands of Linear and Offset end as the preset says (see *mt:ends*), turn their corners
;;  (*mt:corners*), draw their joints or not (*mt:joints*), and hatch each segment along it or
;;  the whole band from the drawing origin (*mt:hatchmodes*). The options of a band (qd:opt,
;;  local of Agl:QuickDraw): (ends extension end-angle corners miter-limit lap joints hatch),
;;  see Agl:QuickDrawBandOpts. A path is a list of (point . bulge): 2D UCS points, each with
;;  the bulge of the arc to the next point (0.0: a straight line).

;;;  2D vectors:
(defun Agl:QdAdd (a b) (list (+ (car a) (car b)) (+ (cadr a) (cadr b))))
;;; Return the 2D vector a - b.
(defun Agl:QdSub (a b) (list (- (car a) (car b)) (- (cadr a) (cadr b))))
;;; Return the 2D vector a times the number s.
(defun Agl:QdMul (a s) (list (* (car a) s) (* (cadr a) s)))
;;; Return the cross product of the 2D vectors a and b (positive when b turns left of a).
(defun Agl:QdCross (a b) (- (* (car a) (cadr b)) (* (cadr a) (car b))))
;;; Return the dot product of the 2D vectors a and b.
(defun Agl:QdDot (a b) (+ (* (car a) (car b)) (* (cadr a) (cadr b))))
;;; Return the vector u turned a quarter turn to the left.
(defun Agl:QdLeft (u) (list (- (cadr u)) (car u)))

;;;  Intersection of the line through a along u and the line through b along v (nil: parallel):
(defun Agl:QdInters (a u b v)
  (inters a (Agl:QdAdd a u) b (Agl:QdAdd b v) nil)
)

;;;  Bulge of the arc from a to b around the center c, the shorter way (0.0 when a or b is c):
(defun Agl:QdBulge (a b c / x y g)
  (setq x (Agl:QdSub a c)
        y (Agl:QdSub b c)
  )
  (if (and (< 1e-12 (distance '(0.0 0.0) x)) (< 1e-12 (distance '(0.0 0.0) y)))
    (progn
      (setq g (/ (atan (Agl:QdCross x y) (Agl:QdDot x y)) 4.0))
      (/ (sin g) (cos g))
    )
    0.0
  )
)

;;;  Bulge of the half circle from a to b that passes on the side of the point q:
(defun Agl:QdHalf (a b q)
  (if (< (Agl:QdCross (Agl:QdSub b a) (Agl:QdSub q a)) 0.0) 1.0 -1.0)
)

;;;  The path p the other way: each arc keeps its bulge, of the other sign, on the point it
;;;  now starts from; the last point gets 0.0:
(defun Agl:QdReverse (p / res prev)
  (setq prev 0.0)
  (foreach x p
    (setq res  (cons (cons (car x) (- prev)) res)
          prev (cdr x)
    )
  )
  res
)

;;;  The default options of a band (as before they could be set): square ends, mitered
;;;  corners (limit 4), joints drawn, the hatch following the line:
(defun Agl:QuickDrawBandDefaults ()
  (list "Square" nil (/ pi 4.0) "Mitered" 4.0 "First" "Interrupted" "Line")
)

;;;  Ask a key of the list lst (*mt:ends*, *mt:corners*, without Ask) for a band, the last one
;;;  given by default (the user setting env, else def):
(defun Agl:QuickDrawAskKey (msg lst env def / k)
  (if (assoc (getenv env) lst) (setq def (getenv env)))
  (initget (Agl:LM:lst->str (mapcar 'car lst) " "))
  (if (setq k (getkword (strcat "\n" msg " [" (Agl:LM:lst->str (mapcar 'car lst) "/") "] <" def ">: ")))
    (setq def k)
  )
  (setenv env def)
  def
)

;;;  The options of a band from the material mat (its behavior columns, see *mt:ends*): its
;;;  ends and corners asked now when they are Ask when drawn; the extension nil for half the
;;;  width, the end angle in radians:
(defun Agl:QuickDrawBandOpts (mat / e c eo co)
  ;;  Their own ends (61) and corners (62) when they are checked, else the defaults (the
  ;;  ends and corners of the material kept for when they are checked again):
  (setq eo (= "1" (nth 61 mat))
        co (= "1" (nth 62 mat))
        e  (if eo (cond ((nth 51 mat)) ("Square")) "Square")
        c  (if co (cond ((nth 54 mat)) ("Mitered")) "Mitered")
  )
  (if (= "Ask" e) (setq e (Agl:QuickDrawAskKey "Ends" (cdr *mt:ends*) "DynalispQuickDrawEnds" "Square")))
  (if (= "Ask" c) (setq c (Agl:QuickDrawAskKey "Corners" (cdr *mt:corners*) "DynalispQuickDrawCorners" "Mitered")))
  (list e
        (if eo (distof (cond ((nth 52 mat)) ("")) 2))
        (* pi (/ (cond ((and eo (distof (cond ((nth 53 mat)) ("")) 2))) (45.0)) 180.0))
        c
        (cond ((and co (distof (cond ((nth 55 mat)) ("")) 2))) (4.0))
        (cond ((and co (nth 56 mat))) ("First"))
        (cond ((and co (nth 57 mat))) ("Interrupted"))
        (cond ((nth 58 mat)) ("Line"))
  )
)

;;;  Ends option of the prompts of Linear and Offset: the ends of the next bands (qd:opt), with
;;;  the extension of Extended and the angle of Angled:
(defun Agl:QuickDrawAskEnds (/ k v)
  (initget "Square Open Extended Round Angled")
  (if (setq k (getkword (strcat "\nEnds [Square/Open/Extended/Round/Angled] <" (car qd:opt) ">: ")))
    (setq qd:opt (Remote>>Agl:ListSubst qd:opt 0 k))
  )
  (cond
    ((= "Extended" (car qd:opt))
     (initget 4)
     (if (setq v (getdist (strcat "\nExtension <" (if (cadr qd:opt) (rtos (cadr qd:opt)) "half the width") ">: ")))
       (setq qd:opt (Remote>>Agl:ListSubst qd:opt 1 v))
     )
    )
    ((= "Angled" (car qd:opt))
     (if (and (setq v (getreal (strcat "\nEnd angle, -80 to 80 <" (rtos (/ (* 180.0 (caddr qd:opt)) pi) 2 2) ">: ")))
              (<= -80.0 v 80.0)
         )
       (setq qd:opt (Remote>>Agl:ListSubst qd:opt 2 (* pi (/ v 180.0))))
     )
    )
  )
)

;;;  Corners option of the prompts of Linear and Offset: the corners, joints or hatch of the
;;;  next bands (qd:opt):
(defun Agl:QuickDrawAskCorners (/ k)
  (initget "Mitered Beveled Round Lapped Joints Hatch")
  (setq k (getkword (strcat "\nCorners [Mitered/Beveled/Round/Lapped/Joints/Hatch] <" (nth 3 qd:opt) ">: ")))
  (cond
    ((= "Joints" k)
     (initget "Interrupted Uninterrupted")
     (if (setq k (getkword (strcat "\nJoints [Interrupted/Uninterrupted] <" (nth 6 qd:opt) ">: ")))
       (setq qd:opt (Remote>>Agl:ListSubst qd:opt 6 k))
     )
    )
    ((= "Hatch" k)
     (initget "Line Origin")
     (if (setq k (getkword (strcat "\nHatch following the line or from the drawing origin [Line/Origin] <" (nth 7 qd:opt) ">: ")))
       (setq qd:opt (Remote>>Agl:ListSubst qd:opt 7 k))
     )
    )
    (k (setq qd:opt (Remote>>Agl:ListSubst qd:opt 3 k)))
  )
)

;;;  The point where the borders at d from the line (positive: on its left) of the segment of
;;;  direction ui and of the next one of direction uj meet, at the corner p (the border of the
;;;  first segment when they are parallel):
(defun Agl:QdMiter (p ui uj d / a)
  (setq a (Agl:QdAdd p (Agl:QdMul (Agl:QdLeft ui) d)))
  (cond ((Agl:QdInters a ui (Agl:QdAdd p (Agl:QdMul (Agl:QdLeft uj) d)) uj)) (a))
)

;;;  How the band turns at the corner p, from the segment of direction ui to the next one of
;;;  direction uj, its borders at dl and dr (the whole band, see Agl:QuickDrawSides), width w,
;;;  options opt: the corners of opt, Mitered beveled when its miter is longer than the limit
;;;  (x the width, from the inner corner); nil when the band goes straight on. The same for
;;;  every layer of an assembly, so their corners meet:
(defun Agl:QdTrim (p ui uj dl dr w opt / turn trim)
  (setq turn (Agl:QdCross ui uj))
  (if (< 1e-9 (abs turn))
    (progn
      (setq trim (nth 3 opt))
      (if (and (= "Mitered" trim)
               (< (* w (nth 4 opt))
                  (distance (Agl:QdMiter p ui uj (if (< 0.0 turn) dl dr)) (Agl:QdMiter p ui uj (if (< 0.0 turn) dr dl)))
               )
          )
        (setq trim "Beveled")
      )
      trim
    )
  )
)

;;;  The border at d from the line at the corner p (from the segment of direction ui to the
;;;  next one of direction uj), the corners trim (see Agl:QdTrim). Returns (end start whole
;;;  split): the end of that border on the first segment and its start on the next one (paths
;;;  along the line), the border of the whole band through the corner (a path), and the point
;;;  of it where the outlines of the two segments meet. On the inner side of the turn, with
;;;  Mitered and Lapped and when the band goes straight on: the miter point. On the outer side,
;;;  Beveled: a line across the corner, Round: an arc around p, both split in their middle:
(defun Agl:QdBorderAt (p ui uj d trim / ni nj oi oj s m)
  (setq ni (Agl:QdLeft ui)
        nj (Agl:QdLeft uj)
  )
  (if (and (member trim '("Beveled" "Round"))
           (< 1e-9 (abs d))
           ;;  The outer side: on the right of a turn to the left, or the other way:
           (if (< 0.0 (Agl:QdCross ui uj)) (< d 0.0) (< 0.0 d))
      )
    (progn
      (setq oi (Agl:QdAdd p (Agl:QdMul ni d))
            oj (Agl:QdAdd p (Agl:QdMul nj d))
            s  (if (= "Round" trim)
                 ;;  The middle of the arc, on the side of d:
                 (Agl:QdAdd p (Agl:QdMul (Agl:QuickDrawUnit (Agl:QdAdd ni nj)) d))
                 (Agl:QdMul (Agl:QdAdd oi oj) 0.5)
               )
      )
      (if (= "Round" trim)
        (list (list (cons oi (Agl:QdBulge oi s p)) (cons s 0.0))
              (list (cons s (Agl:QdBulge s oj p)) (cons oj 0.0))
              (list (cons oi (Agl:QdBulge oi oj p)) (cons oj 0.0))
              s
        )
        (list (list (cons oi 0.0) (cons s 0.0))
              (list (cons s 0.0) (cons oj 0.0))
              (list (cons oi 0.0) (cons oj 0.0))
              s
        )
      )
    )
    (progn
      (setq m (Agl:QdMiter p ui uj d))
      (list (list (cons m 0.0)) (list (cons m 0.0)) (list (cons m 0.0)) m)
    )
  )
)

;;;  The corner of a band (or of a layer of an assembly) at the point p of its line, between
;;;  the segment of direction ui and the next one of direction uj, its borders at dl and dr
;;;  from the line, the corners trim of the whole band (see Agl:QdTrim), options opt. Returns
;;;  (end start left right joint): the end of the outline of the first segment (a path from
;;;  its left border to its right one), the start of the outline of the next one (from its
;;;  right border to its left one), the left and the right borders at the corner (paths along
;;;  the line), and the joint of the two outlines (two points, drawn with Interrupted joints):
(defun Agl:QdCorner (p ui uj dl dr trim opt / ni nj lft din dout ai aj oi oj c m k io jo l r)
  (setq ni (Agl:QdLeft ui)
        nj (Agl:QdLeft uj)
  )
  (cond
    ;;  Straight on: the outlines meet square across the line:
    ((not trim)
     ((lambda (a b)
        (list (list (cons a 0.0) (cons b 0.0)) (list (cons b 0.0) (cons a 0.0)) (list (cons a 0.0)) (list (cons b 0.0)) (list a b))
      )
       (Agl:QdAdd p (Agl:QdMul ni dl))
       (Agl:QdAdd p (Agl:QdMul ni dr))
     )
    )
    ;;  Lapped: the segment that runs through goes to the outer border of the other one, the
    ;;  other one stops at its inner border; k: where they meet on the outer side. Turning
    ;;  left, the inner side is the left border (the other way turning right):
    ((= "Lapped" trim)
     (setq lft  (< 0.0 (Agl:QdCross ui uj))
           din  (if lft dl dr)
           dout (if lft dr dl)
           ai   (Agl:QdAdd p (Agl:QdMul ni din))
           aj   (Agl:QdAdd p (Agl:QdMul nj din))
           oi   (Agl:QdAdd p (Agl:QdMul ni dout))
           oj   (Agl:QdAdd p (Agl:QdMul nj dout))
           c    (Agl:QdMiter p ui uj din)
           m    (Agl:QdMiter p ui uj dout)
     )
     (if (= "First" (nth 5 opt))
       (setq k  (cond ((Agl:QdInters ai ui oj uj)) (c))
             io (list (cons k 0.0) (cons m 0.0))
             jo (list (cons k 0.0) (cons c 0.0))
       )
       (setq k  (cond ((Agl:QdInters oi ui aj uj)) (c))
             io (list (cons c 0.0) (cons k 0.0))
             jo (list (cons m 0.0) (cons k 0.0))
       )
     )
     (list (if lft io (Agl:QdReverse io))
           (if lft jo (Agl:QdReverse jo))
           (list (cons (if lft c m) 0.0))
           (list (cons (if lft m c) 0.0))
           (list c k)
     )
    )
    ;;  Mitered, Beveled, Round: each border as Agl:QdBorderAt makes it, the outlines meet
    ;;  on the line from the split of the left border to that of the right one:
    (T
     (setq l (Agl:QdBorderAt p ui uj dl trim)
           r (Agl:QdBorderAt p ui uj dr trim)
     )
     (list (append (car l) (Agl:QdReverse (car r)))
           (append (Agl:QdReverse (cadr r)) (cadr l))
           (caddr l)
           (caddr r)
           (list (cadddr l) (cadddr r))
     )
    )
  )
)

;;;  Bulge of the arc from a to b around the center c that passes on the side of the point q
;;;  when it is a half circle (else the shorter way):
(defun Agl:QdArc (a b c q / x y)
  (setq x (Agl:QdSub a c)
        y (Agl:QdSub b c)
  )
  (if (and (< (abs (Agl:QdCross x y)) (* 1e-9 (max 1.0 (Agl:QdDot x x)))) (< (Agl:QdDot x y) 0.0))
    (Agl:QdHalf a b q)
    (Agl:QdBulge a b c)
  )
)

;;;  The point at d from the line (positive: on its left) of the end of a band at the point a
;;;  of its line, its segment of direction u, the borders of the whole band at (dl dr) bd,
;;;  width w, options opt. start T: the start of the band, else its end. Square and Open:
;;;  across at a; Extended: moved out along the line (by half the width when the extension
;;;  is empty); Angled: turned around a (a layer: around its own line); Round: on the half circle across the whole band:
(defun Agl:QdEndPt (a u d bd w opt start / k e dc)
  (setq k (car opt)
        e 0.0
  )
  (cond
    ((= "Extended" k) (setq e (cond ((cadr opt)) ((/ w 2.0)))))
    ;;  Around the line (a layer of an assembly: its own line, nth 8 of opt):
    ((= "Angled" k) (setq e (* (- d (cond ((nth 8 opt)) (0.0))) (/ (sin (caddr opt)) (cos (caddr opt))))))
    ((= "Round" k)
     (setq dc (/ (+ (car bd) (cadr bd)) 2.0)
           e  (sqrt (max 0.0 (- (* w w 0.25) (* (- d dc) (- d dc)))))
     )
    )
  )
  ;;  Out of the band: back along the line at its start (Angled: the same way at both ends):
  (if (and start (/= "Angled" k)) (setq e (- e)))
  (Agl:QdAdd (Agl:QdAdd a (Agl:QdMul (Agl:QdLeft u) d)) (Agl:QdMul u e))
)

;;;  The end of a band (or of a layer of an assembly) at the point a of its line, its segment
;;;  of direction u, its borders at dl and dr, the borders of the whole band bd, width w (of
;;;  the whole band), options opt (see Agl:QdEndPt). start T: the start of the band, a path
;;;  from its right border to its left one; else its end, from its left border to its right
;;;  one. Round: its part of the half circle across the whole band, outward (a layer inside
;;;  the band reaches it along its borders):
(defun Agl:QdEnd (a u dl dr bd w opt start / n l r ql qr c)
  (setq n (Agl:QdLeft u)
        l (Agl:QdEndPt a u dl bd w opt start)
        r (Agl:QdEndPt a u dr bd w opt start)
  )
  (if (= "Round" (car opt))
    (setq ql (Agl:QdAdd a (Agl:QdMul n dl))
          qr (Agl:QdAdd a (Agl:QdMul n dr))
          c  (Agl:QdAdd a (Agl:QdMul n (/ (+ (car bd) (cadr bd)) 2.0)))
    )
  )
  (cond
    ((/= "Round" (car opt)) (if start (list (cons r 0.0) (cons l 0.0)) (list (cons l 0.0) (cons r 0.0))))
    (start
     (list (cons qr 0.0) (cons r (Agl:QdArc r l c (Agl:QdAdd c (Agl:QdMul u (- w))))) (cons l 0.0) (cons ql 0.0))
    )
    ((list (cons ql 0.0) (cons l (Agl:QdArc l r c (Agl:QdAdd c (Agl:QdMul u w)))) (cons r 0.0) (cons qr 0.0)))
  )
)

;;;  The path p without its repeated points (each keeps the bulge of the last one):
(defun Agl:QdClean (p / res)
  (foreach x p
    (if (and res (< (distance (car x) (car (car res))) 1e-9))
      (setq res (cons (cons (car (car res)) (cdr x)) (cdr res)))
      (setq res (cons x res))
    )
  )
  (reverse res)
)

;;;  The band of the line pp (2D UCS points; closed: the last point joins the first) between
;;;  its borders at dl and dr from the line (a layer of an assembly, or the whole band): us,
;;;  the direction of each segment; trims, how the band turns at each corner (see
;;;  Agl:QdTrim); bd, the borders of the whole band (dl dr), w its width; options opt. Returns
;;;  (pieces unions borders joints): pieces, the outline of each segment ((path index) ...);
;;;  unions, the outline of the whole band (one path; two around a closed line, the inner one
;;;  an island of the hatch); borders, its border once drawn ((path closed) ...: the union, its
;;;  two sides apart when the ends are Open); joints, the joint at each corner ((a b) ...); sides,
;;;  the pieces of its border (left right start end): its left and right sides along the line
;;;  (paths from its start to its end; around a closed line, loops), the paths across its start
;;;  and its end (nil around a closed line), see Agl:QdLayersBorders:
(defun Agl:QdBandOne (pp closed us trims dl dr bd w opt / np n i cors sc ec pcs st en lf rt un brd)
  (setq np (length pp)
        n  (length us)
        i  0
  )
  ;;  A corner at the end of each segment, but the last one of an open line:
  (foreach tr trims
    (setq cors (cons (Agl:QdCorner (nth (rem (1+ i) np) pp) (nth i us) (nth (rem (1+ i) n) us) dl dr tr opt) cors)
          i    (1+ i)
    )
  )
  (setq cors (reverse cors)
        i    0
  )
  (if (not closed)
    (setq sc (Agl:QdClean (Agl:QdEnd (car pp) (car us) dl dr bd w opt T))
          ec (Agl:QdClean (Agl:QdEnd (last pp) (last us) dl dr bd w opt nil))
    )
  )
  ;;  The outline of each segment: its start, then its end:
  (repeat n
    (setq st  (if (and (not closed) (= i 0)) sc (cadr (nth (rem (+ i n -1) n) cors)))
          en  (if (and (not closed) (= i (1- n))) ec (car (nth i cors)))
          pcs (cons (list (append st en) i) pcs)
          i   (1+ i)
    )
  )
  ;;  The borders along the line:
  (setq lf (apply 'append (mapcar 'caddr cors))
        rt (apply 'append (mapcar 'cadddr cors))
  )
  (if closed
    (setq un  (list lf (Agl:QdReverse rt))
          brd (list (list lf T) (list rt T))
    )
    ;;  Open: the start, the left border, the end, back along the right border:
    (setq un  (list (append sc lf ec (Agl:QdReverse rt)))
          brd (if (= "Open" (car opt))
                (list (list (append (list (last sc)) lf (list (cons (car (car ec)) 0.0))) nil)
                      (list (append (list (cons (car (car sc)) 0.0)) rt (list (cons (car (last ec)) 0.0))) nil)
                )
                (list (list (car un) T))
              )
    )
  )
  (list (reverse pcs)
        un
        brd
        (mapcar '(lambda (x) (nth 4 x)) cors)
        (if closed
          (list lf rt nil nil)
          (list (append (list (cons (car (last sc)) 0.0)) lf (list (cons (car (car ec)) 0.0)))
                (append (list (cons (car (car sc)) 0.0)) rt (list (cons (car (last ec)) 0.0)))
                sc
                ec
          )
        )
  )
)

;;;  The line at d from the line pp (a join of two layers of an assembly, a Line layer): the
;;;  border at d of the band (see Agl:QdBandOne), from its start to its end. Returns (path
;;;  closed):
(defun Agl:QdLineAt (pp closed us trims d bd w opt / np n i res)
  (setq np (length pp)
        n  (length us)
        i  0
  )
  (foreach tr trims
    (setq res (append res (caddr (Agl:QdBorderAt (nth (rem (1+ i) np) pp) (nth i us) (nth (rem (1+ i) n) us) d tr)))
          i   (1+ i)
    )
  )
  (if closed
    (list res T)
    (list (append (list (cons (Agl:QdEndPt (car pp) (car us) d bd w opt T) 0.0))
                  res
                  (list (cons (Agl:QdEndPt (last pp) (last us) d bd w opt nil) 0.0))
          )
          nil
    )
  )
)

;;;  How the band of the line pp (closed: the last point joins the first) turns at each of its
;;;  corners (see Agl:QdTrim), us the direction of each segment, its borders bd (dl dr), width
;;;  w, options opt:
(defun Agl:QdTrims (pp closed us bd w opt / np n i res)
  (setq np (length pp)
        n  (length us)
        i  0
  )
  (repeat (if closed n (1- n))
    (setq res (cons (Agl:QdTrim (nth (rem (1+ i) np) pp) (nth i us) (nth (rem (1+ i) n) us) (car bd) (cadr bd) w opt) res)
          i   (1+ i)
    )
  )
  (reverse res)
)

;;;  The geometry of the band of the line pp (see Agl:QdBandOne) made of the layers lays,
;;;  ((dl dr [lopt [bkey]]) ...) from its left border to its right one, options opt, and the
;;;  lines at the distances offs from the line. Every layer turns its corners and ends as the
;;;  whole band does, so they meet; a layer with its own options lopt (its own band settings)
;;;  turns and ends as a band of its own, across its own thickness. Returns (layers borders
;;;  joints lines): layers, the pieces and unions of each layer ((pieces unions) ...);
;;;  borders, the border of the whole band ((path closed [key]) ...); joints, those drawn (the
;;;  joints Interrupted: (a b [key]) ...); lines, ((path closed) ...) for offs. When a layer
;;;  has its own options or its own border (bkey), each layer is outlined apart (see
;;;  Agl:QdLayersBorders):
(defun Agl:QdBandLayers (pp closed lays opt offs / bd w np n i us trims res bj)
  (setq bd (list (car (car lays)) (cadr (last lays)))
        w  (- (car bd) (cadr bd))
        np (length pp)
        n  (if closed np (1- np))
        i  0
  )
  (repeat n
    (setq us (cons (Agl:QuickDrawUnit (Agl:QdSub (nth (rem (1+ i) np) pp) (nth i pp))) us)
          i  (1+ i)
    )
  )
  (setq us    (reverse us)
        trims (Agl:QdTrims pp closed us bd w opt)
        res   (mapcar '(lambda (ly / sd lw)
                         (if (caddr ly)
                           (progn
                             (setq sd (list (car ly) (cadr ly))
                                   lw (- (car ly) (cadr ly))
                             )
                             (Agl:QdBandOne pp closed us (Agl:QdTrims pp closed us sd lw (caddr ly)) (car ly) (cadr ly) sd lw (caddr ly))
                           )
                           (Agl:QdBandOne pp closed us trims (car ly) (cadr ly) bd w opt)
                         )
                       )
                      lays
              )
        bj    (if (vl-some '(lambda (ly) (or (caddr ly) (cadddr ly))) lays)
                (Agl:QdLayersBorders lays res opt closed)
                (list (caddr (if (cdr lays) (Agl:QdBandOne pp closed us trims (car bd) (cadr bd) bd w opt) (car res)))
                      (if (= "Interrupted" (nth 6 opt)) (apply 'append (mapcar 'cadddr res)))
                )
              )
  )
  (list (mapcar '(lambda (x) (list (car x) (cadr x))) res)
        (car bj)
        (cadr bj)
        (mapcar '(lambda (d) (Agl:QdLineAt pp closed us trims d bd w opt)) offs)
  )
)

;;;  T when the paths a and b are the same (their points and bulges):
(defun Agl:QdSamePath (a b)
  (and (= (length a) (length b))
       (vl-every '(lambda (x y) (and (< (distance (car x) (car y)) 1e-8) (equal (cdr x) (cdr y) 1e-8))) a b)
  )
)

;;;  The borders and the joints of the layers lays of an assembly ((dl dr lopt bkey) ...) when
;;;  some have their own band settings (lopt) or their own border (bkey): res, their geometry
;;;  (see Agl:QdBandOne); opt, the options of the band. Each layer is outlined as it ends: its
;;;  sides, its start and end (but Open). Its start, its end and the sides of the band are its
;;;  Border lines (key nil: the border of the preset, see Agl:QuickDrawMat); the line between
;;;  two layers is drawn once when they meet on it (twice when they turn their corners apart):
;;;  by the layer with its own border (the first one when both have one), else as the Dividing
;;;  lines (qd:inner; not drawn when they are off). A layer with its own border draws all its
;;;  lines on its layer key, its whole outline as one closed polyline when it has it. The
;;;  joints of each layer when its joints are drawn (Interrupted), on its key. Returns (borders
;;;  joints): ((path closed key) ...); ((a b key) ...):
(defun Agl:QdLayersBorders (lays res opt closed / n i ly x o k nk sd nsd own jts out pcs)
  (setq n   (length lays)
        own (mapcar '(lambda (ly) nil) lays)
        i   0
  )
  (while (< i n)
    (setq ly (nth i lays)
          x  (nth i res)
          o  (cond ((caddr ly)) (opt))
          k  (cadddr ly)
          sd (nth 4 x)
    )
    ;;  Its start and its end:
    (if (and (not closed) (/= "Open" (car o)))
      (setq own (Agl:QdOwnAdd (Agl:QdOwnAdd own i (caddr sd) nil k) i (cadddr sd) nil k))
    )
    ;;  The left side of the first layer, the right side of the last one:
    (if (= i 0) (setq own (Agl:QdOwnAdd own i (car sd) closed k)))
    (if (= i (1- n))
      (setq own (Agl:QdOwnAdd own i (cadr sd) closed k))
      ;;  Its right side and the left side of the next layer:
      (progn
        (setq nsd (nth 4 (nth (1+ i) res))
              nk  (cadddr (nth (1+ i) lays))
        )
        (cond
          ((not (Agl:QdSamePath (cadr sd) (car nsd)))
           (if (or k qd:inner) (setq own (Agl:QdOwnAdd own i (cadr sd) closed (cond (k) (qd:inner)))))
           (if (or nk qd:inner) (setq own (Agl:QdOwnAdd own (1+ i) (car nsd) closed (cond (nk) (qd:inner)))))
          )
          (k (setq own (Agl:QdOwnAdd own i (cadr sd) closed k)))
          (nk (setq own (Agl:QdOwnAdd own (1+ i) (car nsd) closed nk)))
          (qd:inner (setq own (Agl:QdOwnAdd own i (cadr sd) closed qd:inner)))
        )
      )
    )
    (if (= "Interrupted" (nth 6 o))
      (setq jts (append jts (mapcar '(lambda (j) (list (car j) (cadr j) k)) (cadddr x))))
    )
    (setq i (1+ i))
  )
  (setq i 0)
  (foreach pcs own
    (setq ly (nth i lays)
          k  (cadddr ly)
          o  (cond ((caddr ly)) (opt))
          i  (1+ i)
    )
    (setq out (append out
                      (if (and k (not closed) (/= "Open" (car o)) (= 4 (length pcs)))
                        (list (list (car (cadr (nth (1- i) res))) T k))
                        pcs
                      )
              )
    )
  )
  (list out jts)
)

;;;  The pieces own of the layers (see Agl:QdLayersBorders) with the path p (closed or not) on
;;;  the key k added to those of the layer i:
(defun Agl:QdOwnAdd (own i p closed k)
  (Remote>>Agl:ListSubst own i (append (nth i own) (list (list p closed k))))
)

;;;  The geometry of the band of the line pp (closed: the last point joins the first), width
;;;  w, justification jus, options opt. Returns (pieces unions borders joints), see
;;;  Agl:QdBandOne:
(defun Agl:QdBand (pp closed w jus opt / g)
  (setq g (Agl:QdBandLayers pp closed (list (Agl:QuickDrawSides w jus)) opt nil))
  (list (car (car (car g))) (cadr (car (car g))) (cadr g) (caddr g))
)

;;;  A polyline of the path p (2D UCS points at the elevation z), closed or not, on the current
;;;  layer, the repeated points dropped. Returns its ename:
(defun Agl:QdPline (p closed z / res w)
  (foreach x p
    (if (and res (< (distance (car x) (car (car res))) 1e-9))
      (setq res (cons (cons (car (car res)) (cdr x)) (cdr res)))
      (setq res (cons x res))
    )
  )
  (setq res (reverse res))
  (if (and closed (cddr res) (< (distance (car (car res)) (car (last res))) 1e-9))
    (setq res (reverse (cdr (reverse res))))
  )
  (setq w (mapcar '(lambda (x) (trans (list (car (car x)) (cadr (car x)) z) 1 0)) res))
  (entmakex
    (append (list '(0 . "LWPOLYLINE")
                  '(100 . "AcDbEntity")
                  (cons 8 (getvar "CLAYER"))
                  '(100 . "AcDbPolyline")
                  (cons 90 (length res))
                  (cons 70 (if closed 1 0))
                  (cons 38 (caddr (car w)))
            )
            (apply 'append (mapcar '(lambda (x y) (list (list 10 (car y) (cadr y)) (cons 42 (cdr x)))) res w))
    )
  )
)

;;;  The points of the arc from a to b of bulge bu (a straight line: a only), b left out, the
;;;  arc as 8 chords:
(defun Agl:QdArcPts (a b bu / th s d c r a0 i res)
  (if (< (abs bu) 1e-9)
    (list a)
    (progn
      (setq th (* 4.0 (atan bu))
            s  (/ (distance a b) 2.0)
            d  (/ s (/ (sin (/ th 2.0)) (cos (/ th 2.0))))
            c  (Agl:QdAdd (Agl:QdMul (Agl:QdAdd a b) 0.5) (Agl:QdMul (Agl:QdLeft (Agl:QuickDrawUnit (Agl:QdSub b a))) d))
            r  (distance c a)
            a0 (angle c a)
            i  0
      )
      (repeat 8
        (setq res (cons (polar c (+ a0 (* th (/ i 8.0))) r) res)
              i   (1+ i)
        )
      )
      (reverse res)
    )
  )
)

;;;  Draw the path p (closed or not) as temporary vectors:
(defun Agl:QdGrPath (p closed / pts)
  (if closed (setq p (append p (list (car p)))))
  (while (cdr p)
    (setq pts (append pts (Agl:QdArcPts (car (car p)) (car (cadr p)) (cdr (car p))))
          p   (cdr p)
    )
  )
  (setq pts (append pts (list (car (car p)))))
  (mapcar '(lambda (a b) (grdraw a b -1 0)) pts (cdr pts))
)

;;;  Preview of the band of the geometry g (see Agl:QdBand) with the options opt: its border,
;;;  and its joints when they are drawn:
(defun Agl:QdGrBand (g opt)
  (foreach b (caddr g) (Agl:QdGrPath (car b) (cadr b)))
  (if (= "Interrupted" (nth 6 opt))
    (foreach j (cadddr g) (grdraw (car j) (cadr j) -1 0))
  )
)

;;;  The borders of the bands drawn apart from their hatches (qd:borders, ((path closed z key)
;;;  ...), and qd:borderents, the borders of curves already made, see Agl:QuickDrawCurveBand:
;;;  enames, or (ename . key)), made or brought to the front after the hatches, so they are
;;;  drawn over them: on the outline layer key of the material mat with its border settings;
;;;  none when it has no border (an assembly: its Border lines, see Agl:QuickDrawAsmBorder). A
;;;  border with a key is drawn even without border: the Dividing lines of an assembly, or the
;;;  lines of a layer with its own border, on their layer key with the properties they
;;;  override (see Agl:QuickDrawBorderKey):
(defun Agl:QuickDrawBorderMake (mat / ss nob e k)
  (setq nob (= "1" (nth 31 mat))
        ss  (ssadd)
  )
  (foreach b qd:borders
    (if (and (or (cadddr b) (not nob)) (setq e (Agl:QdPline (car b) (cadr b) (caddr b))))
      (if (cadddr b)
        (Agl:QuickDrawBorderKey e (cadddr b))
        (progn
          (Remote>>Agl:LayerKeyApply e (nth 7 mat))
          (Remote>>Agl:MaterialProps e mat 'border)
        )
      )
    )
  )
  (foreach x qd:borderents
    (setq e (if (listp x) (car x) x)
          k (if (listp x) (cdr x))
    )
    (cond
      ((not (entget e)))
      (k (Agl:QuickDrawBorderKey e k) (ssadd e ss))
      (nob (entdel e))
      (T
       (Remote>>Agl:LayerKeyApply e (nth 7 mat))
       (Remote>>Agl:MaterialProps e mat 'border)
       (ssadd e ss)
      )
    )
  )
  (if (< 0 (sslength ss)) (command "_.draworder" ss "" "_f"))
)

;;;  The border e on the key k of a line: a layer key, its properties ByLayer; or a border of
;;;  an assembly (the border of a layer, its Dividing lines, see Agl:QuickDrawLayerBorder), on
;;;  its layer key with the properties it overrides:
(defun Agl:QuickDrawBorderKey (e k)
  (if (listp k)
    (progn
      (Remote>>Agl:LayerKeyApply e (nth 7 k))
      (Remote>>Agl:MaterialProps e k 'border)
    )
    (Remote>>Agl:LayerKeyApply e k)
  )
)

;;-------------------------=={ Assembly }==------------------------;;

;;  An assembly makes the band of Linear of several layers side by side (a wall: gypsum,
;;  studs and insulation, sheathing, an air space, brick...), from its left border to its
;;  right one looking from the start point: the layers of the assembly preset of the preset
;;  (see Remote>>Agl:MaterialLayers, edited in the Assembly Presets window). A layer is a band
;;  of its thickness hatched with its material, its hatch scaled and placed as its own band
;;  settings say (Scale by width: the thickness as the width; Origin on line). A layer of the Void material (no pattern) or without
;;  its hatch is a space. The width of the band is the total of the layers, the line on its
;;  center or one of its borders (the justification of the preset). Every layer ends and
;;  turns its corners with the whole band (the ends and corners of the preset), and the lines
;;  are drawn once, apart from the hatches: its Border lines (its faces, its ends and its
;;  joints, Interrupted) and its Dividing lines (the joins of its layers), each as its
;;  assembly preset sets them, but where a layer has its own border.
;;  The layers of the band drawn (qd:layers, local of Agl:QuickDraw): ((kind thickness mat
;;  key name) ...), see Agl:QuickDrawLayersGet.

;;;  The width of the band of the layers lys (resolved, see Agl:QuickDrawLayersGet):
(defun Agl:QuickDrawLayersWidth (lys)
  (apply '+ (cons 0.0 (mapcar 'cadr lys)))
)

;;;  The layers of the assembly of the material mat (its behaviors, see Agl:QuickDrawMat: its
;;;  assembly preset, see Agl:QuickDrawAsmLayers), nil
;;;  when its assembly is off or has no thickness: ((kind thickness mat key name lopt bkey
;;;  ljus core n) ...). A Hatch layer (P) has its material, with the scale and the origin of its
;;;  hatch of its own band settings when they are on (Scale by width, Origin on line; else the
;;;  scale of the material, the origin on the line of the layer, see Agl:QuickDrawLayerMat),
;;;  its name, the options of its own band settings when they are on (see
;;;  Agl:QuickDrawLayerOpts, nil: those of the band), its own border when it has one (nil: none;
;;;  see Agl:QuickDrawLayerBorder), the line of the layer its own band settings align its hatch to
;;;  (Center: its middle, Edge: its border nearer to the line of the band, Hatch aligned to
;;;  Layer center or Layer edge, see Agl:QuickDrawLayerPivot and Agl:QuickDrawLayerHatch; nil:
;;;  none, its middle), T when it is a load-bearing layer (see Agl:QuickDrawLayersCore) and its
;;;  number in the assembly preset (1 the first; written on its hatches, see
;;;  Remote>>Agl:MaterialTagSet). A layer whose material no longer exists is drawn as a space
;;;  (S), with a message. The
;;;  lines between the layers of the assembly, its Dividing lines: qd:inner (see
;;;  Agl:QuickDrawInner):
(defun Agl:QuickDrawLayersGet (mat / res m w n)
  (if (= "1" (nth 59 mat))
    (progn
      (setq n 0)
      (foreach l (Remote>>Agl:MaterialLayers (Agl:QuickDrawAsmLayers (nth *mt:layerscol* mat)))
        (setq w (cond ((distof (caddr l) 2)) (0.0))
              n (1+ n)
        )
        (cond
          ((setq m (Remote>>Agl:MaterialGet (cadr l)))
           ;;  The layer's own hatch: its layer key in place of the one of its material (index
           ;;  8), the properties it overrides, No hatch when it has none (Has a hatch of the
           ;;  Assembly Presets window):
           (setq m (Remote>>Agl:MaterialHatchOver (Agl:QuickDrawLayerMat m (nth 4 l)) (cons (cond ((cadddr l)) ("")) (cdr (nth 7 l))))
                 m (Remote>>Agl:MaterialNoHatch m (= "0" (car (nth 7 l))))
           )
           (setq res (cons (list "P" w m nil (nth 2 m)
                                 (if (= "1" (car (nth 4 l))) (Agl:QuickDrawLayerOpts (nth 4 l)))
                                 (Agl:QuickDrawLayerBorder (nth 5 l))
                                 (if (= "1" (car (nth 4 l))) (if (= "Edge" (cadr (nth 4 l))) "Edge" "Center"))
                                 (= "1" (nth 6 l))
                                 n
                           )
                           res
                     )
           )
          )
          (T
           (princ (strcat "\n--> Assembly: the material of a layer no longer exists (" (cadr l) "), drawn as a space."))
           (setq res (cons (list "S" w nil nil "") res))
          )
        )
      )
      (setq res (reverse res))
      (if (< 0.0 (Agl:QuickDrawLayersWidth res))
        res
        (progn (princ "\n--> Assembly: no layer with a thickness, drawn as one band.") nil)
      )
    )
  )
)

;;;  The material m of a Hatch layer of an assembly with the scale and the origin of its hatch
;;;  (the behavior columns 37 to 40 and 46 of a material, see *mt:behaviortiles*) of its own
;;;  band settings b (see Remote>>Agl:MaterialLayers) when they are on, else off (the scale of
;;;  the material, the origin on the line of the layer, see Agl:QuickDrawLayerHatch); the
;;;  hatch of its band along the line (58; a layer aligns its hatch with its own band settings,
;;;  see Agl:QuickDrawLayerOpts). Only a preset gives a material its behaviors (see
;;;  Agl:QuickDrawMat): those it holds are not read for a layer:
(defun Agl:QuickDrawLayerMat (m b / on org)
  (setq on  (= "1" (car b))
        org (and on (= "1" (nth 11 b)))
  )
  (foreach x (list (list 37 (if on (nth 9 b) "0"))
                   (list 38 (if on (nth 10 b) "1"))
                   (list 39 (if org "1" "0"))
                   (list 40 (if org (nth 13 b) "0"))
                   (list 46 (if org (nth 12 b) "0"))
                   (list 58 "Line")
             )
    (setq m (Remote>>Agl:ListSubst m (car x) (cadr x)))
  )
  m
)

;;;  The own border d of a layer of an assembly (see Remote>>Agl:MaterialLayers: on key, then
;;;  the properties it overrides) as the border columns of a material (its layer key at 7, its
;;;  overrides from 12, see Remote>>Agl:MaterialProps), nil when it has none:
(defun Agl:QuickDrawLayerBorder (d)
  (if (and (= "1" (car d)) (/= "" (cadr d)))
    (append '(nil nil nil nil nil nil nil) (list (cadr d)) '(nil nil nil nil)
            (if (= 12 (length d)) (cddr d) (Agl:LM:sublst *mt:new* 12 10))
    )
  )
)

;;;  The options of a band (see Agl:QuickDrawBandOpts) of the own band settings b of a layer of
;;;  an assembly (see Remote>>Agl:MaterialLayers: on hatch ends extension angle corners miter
;;;  lap joints), never asked (Ask: the default):
(defun Agl:QuickDrawLayerOpts (b / e c)
  (setq e (if (assoc (nth 2 b) (cdr *mt:ends*)) (nth 2 b) "Square")
        c (if (assoc (nth 5 b) (cdr *mt:corners*)) (nth 5 b) "Mitered")
  )
  (list e
        (distof (nth 3 b) 2)
        (* pi (/ (cond ((distof (nth 4 b) 2)) (45.0)) 180.0))
        c
        (cond ((distof (nth 6 b) 2)) (4.0))
        (if (assoc (nth 7 b) *mt:laps*) (nth 7 b) "First")
        (if (assoc (nth 8 b) *mt:joints*) (nth 8 b) "Interrupted")
        (if (assoc (nth 1 b) *mt:hatchmodes*) (nth 1 b) "Line")
  )
)

;;;  What the layer l is, for the messages:
(defun Agl:QuickDrawLayerName (l)
  (cond
    ((= "P" (car l)) (nth 4 l))
    ("a space")
  )
)

;;;  The options lopt of the layer l of an assembly (see Agl:QuickDrawLayersGet) between dl
;;;  and dr from the line, with the line of the layer after them (nth 8: the distance its
;;;  Angled ends turn around, see Agl:QdEndPt): its middle (its justification Center), or its
;;;  border nearer to the line of the band (Edge); nil without its own band settings:
(defun Agl:QuickDrawLayerPivot (l dl dr / mid)
  (setq mid (/ (+ dl dr) 2.0))
  (if (nth 5 l)
    (append (Agl:LM:sublst (nth 5 l) 0 8)
            (list (cond ((/= "Edge" (nth 7 l)) mid) ((<= 0.0 mid) dr) (dl)))
    )
  )
)

;;;  The layers qd:layers across the band of the line pp (closed: the last point joins the
;;;  first), justification jus, options opt: from the left border of the band to its right one
;;;  (Center, Structural: the line on the middle of the load-bearing layers), from the line toward
;;;  the band when the line is a border ("Right": the band on its left, the layers then the
;;;  other way). Returns (g bands sides keys): g, the geometry of
;;;  the bands of the layers (see Agl:QdBandLayers), with their lines: the joins of two of
;;;  them, its Dividing lines (none when they are off, or when a layer has its own band
;;;  settings or border: each layer is outlined then, see Agl:QdLayersBorders); bands, those
;;;  layers; sides, their borders ((dl dr lopt bkey) ...); keys, the key of each line (the
;;;  Dividing lines, qd:inner):
(defun Agl:QuickDrawLayersBand (pp closed jus opt / cur own lays bands joins)
  (setq cur (cond ((and (= "Structural" jus) (Agl:QuickDrawLayersCore qd:layers)))
                  ((car (Agl:QuickDrawSides (Agl:QuickDrawLayersWidth qd:layers) jus)))
            )
        own (vl-some '(lambda (l) (or (nth 5 l) (nth 6 l))) qd:layers)
  )
  (foreach l (if (= "Right" jus) (reverse qd:layers) qd:layers)
    (if (and bands qd:inner (not own)) (setq joins (cons cur joins)))
    (setq lays  (cons (list cur (- cur (cadr l)) (Agl:QuickDrawLayerPivot l cur (- cur (cadr l))) (nth 6 l)) lays)
          bands (cons l bands)
          cur   (- cur (cadr l))
    )
  )
  (list (Agl:QdBandLayers pp closed (reverse lays) opt (reverse joins))
        (reverse bands)
        (reverse lays)
        (mapcar '(lambda (x) qd:inner) joins)
  )
)

;;;  The hatch origin (WCS) on a segment from a, of direction u (2D UCS), at the elevation z:
;;;  moved by aln along it and by d across it (positive: on its left):
(defun Agl:QuickDrawSegOrigin (a u d aln z)
  (trans (list (+ (car a) (* aln (car u)) (- (* d (cadr u)))) (+ (cadr a) (* aln (cadr u)) (* d (car u))) z) 1 0)
)

;;;  The outlines to hatch of the Hatch layer ly of an assembly: geo, its pieces and unions
;;;  (see Agl:QdBandLayers), sd its borders (dl dr), pp the line, sep: Interrupted joints,
;;;  line: the hatch following the line, z the elevation. As Agl:QuickDrawSegs, each with the
;;;  material of the layer and its hatch scale (the thickness x its width factor, Scale by
;;;  width of its own band settings, see Agl:QuickDrawLayerMat; nil: the scale of its material)
;;;  and the number of the layer in its assembly preset: ((outlines angle origin T fixed mat
;;;  scale n) ...), hatched
;;;  without border (the borders are drawn apart). The hatch origin of the layer: on its line,
;;;  its center (Center, and without its own band settings) or its border nearer to the line
;;;  of the band (Edge), as its own band settings say, moved by its Origin on line (X along
;;;  the line, Y into the layer):
(defun Agl:QuickDrawLayerHatch (pp geo ly sd sep line z / m sc mid d aln)
  (setq m   (caddr ly)
        sc  (if (= "1" (nth 37 m)) (* (cadr ly) (cond ((distof (nth 38 m) 2)) (1.0))))
        mid (/ (+ (car sd) (cadr sd)) 2.0)
        d   (* (cond ((distof (nth 40 m) 2)) (0.0)) (cond (sc) (1.0)))
        ;;  Across: from the center or the border of the layer, then into it (positive: to
        ;;  the left of the line from the center):
        d   (cond
              ((/= "Edge" (nth 7 ly)) (+ mid d))
              ((<= 0.0 mid) (+ (cadr sd) d))
              ((- (car sd) d))
            )
        aln (* (cond ((distof (nth 46 m) 2)) (0.0)) (cond (sc) (1.0)))
  )
  (if (or sep line)
    (mapcar
      '(lambda (pc / a b)
         (setq a (nth (cadr pc) pp)
               b (nth (rem (1+ (cadr pc)) (length pp)) pp)
         )
         (list (Agl:QdPline (car pc) T z)
               (if line (/ (* 180.0 (angle a b)) pi) 0.0)
               (if line (Agl:QuickDrawSegOrigin a (Agl:QuickDrawUnit (Agl:QdSub b a)) d aln z) '(0.0 0.0 0.0))
               T
               (not line)
               m
               sc
               (nth 9 ly)
         )
       )
      (car geo)
    )
    (list (list (mapcar '(lambda (x) (Agl:QdPline x T z)) (cadr geo)) 0.0 '(0.0 0.0 0.0) T T m sc (nth 9 ly)))
  )
)

;;;  The outlines of the assembly qd:layers along the line pp (see Agl:QuickDrawSegs): those of
;;;  each Hatch layer (its joints and its hatch following the line or not as its own band
;;;  settings say, else as the band); the border of the band, the joins of its layers (or the
;;;  outline of each one, on its own border key when it has one), its Line layers and its
;;;  joints (Interrupted) go to qd:borders, drawn after the hatches (see
;;;  Agl:QuickDrawBorderMake):
(defun Agl:QuickDrawLayersSegs (pp closed jus z / opt r g res)
  (setq opt (cond (qd:opt) ((Agl:QuickDrawBandDefaults)))
        r   (Agl:QuickDrawLayersBand pp closed jus opt)
        g   (car r)
  )
  (mapcar '(lambda (geo ly sd / o)
             (setq o (cond ((nth 5 ly)) (opt)))
             (if (= "P" (car ly))
               (setq res (append res (Agl:QuickDrawLayerHatch pp geo ly sd (= "Interrupted" (nth 6 o)) (= "Line" (nth 7 o)) z)))
             )
           )
          (car g)
          (cadr r)
          (caddr r)
  )
  (setq qd:borders (append qd:borders
                           (mapcar '(lambda (x) (list (car x) (cadr x) z (caddr x))) (cadr g))
                           (mapcar '(lambda (x k) (list (car x) (cadr x) z k)) (cadddr g) (cadddr r))
                           (mapcar '(lambda (j) (list (list (cons (car j) 0.0) (cons (cadr j) 0.0)) nil z (caddr j))) (caddr g))
                   )
  )
  res
)

;;-------------------------=={ Offset }==------------------------;;

;;  Offset makes the band of Linear along existing objects (lines, polylines, rectangles,
;;  polygons, circles, arcs, ellipses, splines), with the behaviors of Linear (width, hatch
;;  scale from the width, hatch origin). As the OFFSET command of AutoCAD, a point picked on
;;  a side of each object gives the side of its band: the object is one border of the band,
;;  the band goes toward the point. Both sides: the object is the center of the band. The
;;  objects are kept as they are.
(setq *qd:offsettypes* "LINE,ARC,CIRCLE,ELLIPSE,SPLINE,LWPOLYLINE,POLYLINE")

;;;  The vertices (2D UCS) of e when it is made of straight segments only (a line, a polyline
;;;  without arcs), with whether it is closed and its elevation: (points closed z), nil for a
;;;  curved object. Repeated vertices are dropped:
(defun Agl:QuickDrawStraight (e / ed typ pts closed res)
  (setq ed  (entget e)
        typ (cdr (assoc 0 ed))
  )
  (cond
    ((= "LINE" typ)
     (setq pts (list (trans (cdr (assoc 10 ed)) 0 1) (trans (cdr (assoc 11 ed)) 0 1)))
    )
    ((and (= "LWPOLYLINE" typ) (not (vl-some '(lambda (x) (and (= 42 (car x)) (not (equal 0.0 (cdr x) 1e-9)))) ed)))
     (setq closed (= 1 (logand 1 (cdr (assoc 70 ed))))
           pts    (mapcar '(lambda (x) (trans (list (cadr x) (caddr x) (cdr (assoc 38 ed))) e 1))
                          (vl-remove-if-not '(lambda (x) (= 10 (car x))) ed)
                  )
     )
    )
  )
  (if pts
    (progn
      (foreach p pts
        (if (or (not res) (< 1e-8 (distance (Agl:QuickDraw2d p) (Agl:QuickDraw2d (car res))))) (setq res (cons p res)))
      )
      (setq res (reverse res))
      (if (and closed (cddr res) (< (distance (Agl:QuickDraw2d (car res)) (Agl:QuickDraw2d (last res))) 1e-8))
        (setq res (reverse (cdr (reverse res))))
      )
      (if (and closed (not (cddr res))) (setq closed nil))
      (if (cdr res) (list (mapcar 'Agl:QuickDraw2d res) closed (caddr (car res))))
    )
  )
)

;;;  The justification of the band of the line pp (2D UCS points, closed: the last point joins
;;;  the first) for the side point p (UCS, nil: both sides): the side of p from the segment
;;;  nearest to it. On its left: the line is the right border of the band ("Right"); on its
;;;  right: "Left"; no point: "Center":
(defun Agl:QuickDrawSideJus (pp closed p / segs best bd a b u t0 q d)
  (if (not p)
    "Center"
    (progn
      (setq p    (Agl:QuickDraw2d p)
            segs (mapcar 'list pp (append (cdr pp) (if closed (list (car pp)))))
      )
      (foreach s segs
        (setq a  (car s)
              b  (cadr s)
              u  (mapcar '- b a)
              ;;  The point of the segment nearest to p:
              t0 (max 0.0 (min 1.0 (/ (+ (* (- (car p) (car a)) (car u)) (* (- (cadr p) (cadr a)) (cadr u)))
                                       (+ (* (car u) (car u)) (* (cadr u) (cadr u)))
                                    )
                          )
                 )
              q  (list (+ (car a) (* t0 (car u))) (+ (cadr a) (* t0 (cadr u))))
              d  (distance p q)
        )
        (if (or (not bd) (< d bd)) (setq bd d best s))
      )
      (setq u (mapcar '- (cadr best) (car best)))
      (if (< 0.0 (- (* (car u) (- (cadr p) (cadr (car best)))) (* (cadr u) (- (car p) (car (car best))))))
        "Right"
        "Left"
      )
    )
  )
)

;;;  The curves made by offsetting e by d (enames, nil when AutoCAD cannot offset it), the
;;;  corners of the band (qd:opt); d 0: a copy of e:
(defun Agl:QuickDrawOffsetCurve (e d / o r g)
  (setq o (vlax-ename->vla-object e))
  (cond
    ((equal d 0.0 1e-12)
     (if (not (vl-catch-all-error-p (setq r (vl-catch-all-apply 'vla-Copy (list o)))))
       (list (vlax-vla-object->ename r))
     )
    )
    (T
     ;;  The corners of a polyline with arcs as those of the band (OFFSETGAPTYPE: 0 extended,
     ;;  as Mitered and Lapped; 1 Round; 2 Beveled), restored after:
     (setq g (getvar "OFFSETGAPTYPE"))
     (setvar "OFFSETGAPTYPE" (cond ((= "Round" (nth 3 qd:opt)) 1) ((= "Beveled" (nth 3 qd:opt)) 2) (0)))
     (setq r (vl-catch-all-apply 'vla-Offset (list o d)))
     (setvar "OFFSETGAPTYPE" g)
     (if (not (vl-catch-all-error-p r))
       (mapcar 'vlax-vla-object->ename (vlax-safearray->list (vlax-variant-value r)))
     )
    )
  )
)

;;;  Distance from the point p (UCS) to the curve e:
(defun Agl:QuickDrawDistTo (e p / w)
  (setq w (trans p 1 0))
  (distance w (vlax-curve-getClosestPointTo e w))
)

;;;  The two borders of the band of the curved object e (an arc, a circle, a polyline with
;;;  arcs...), width w: toward the side point p (UCS) as OFFSET does, the copy of e and its
;;;  offset by w on the side of p (both offsets made, the one nearer to p kept); no point: the
;;;  offsets of e by w / 2 on each side. Returns (border border), nil when they cannot be made:
(defun Agl:QuickDrawCurveBorders (e w p / a b)
  (if p
    (progn
      (setq a (Agl:QuickDrawOffsetCurve e w)
            b (Agl:QuickDrawOffsetCurve e (- w))
      )
      (cond
        ((and a b (= 1 (length a)) (= 1 (length b)))
         (if (< (Agl:QuickDrawDistTo (car a) p) (Agl:QuickDrawDistTo (car b) p))
           (progn (entdel (car b)) (setq b (Agl:QuickDrawOffsetCurve e 0.0)))
           (progn (entdel (car a)) (setq a (Agl:QuickDrawOffsetCurve e 0.0)))
         )
        )
        ;;  Only one side can be offset (an arc on its inner side...): that one when it is the
        ;;  side of the point (nearer to it than the object), else none:
        ((and (= 1 (length a)) (not b) (< (Agl:QuickDrawDistTo (car a) p) (Agl:QuickDrawDistTo e p)))
         (setq b (Agl:QuickDrawOffsetCurve e 0.0))
        )
        ((and (= 1 (length b)) (not a) (< (Agl:QuickDrawDistTo (car b) p) (Agl:QuickDrawDistTo e p)))
         (setq a (Agl:QuickDrawOffsetCurve e 0.0))
        )
        (T (foreach x (append a b) (entdel x)) (setq a nil b nil))
      )
    )
    (setq a (Agl:QuickDrawOffsetCurve e (/ w 2.0))
          b (Agl:QuickDrawOffsetCurve e (/ w -2.0))
    )
  )
  ;;  One curve per border (an offset that splits into several pieces is not used):
  (if (and (= 1 (length a)) (= 1 (length b)))
    (list (car a) (car b))
    (progn (foreach x (append a b) (if (entget x) (entdel x))) nil)
  )
)

;;;  The closing piece of the band of the curved object e between the ends a and b (WCS) of
;;;  its borders: a line, or a half circle outward for Round ends (a polyline arc, on the side
;;;  of the end of e it is nearer to); sq T: a line. Extended and Angled ends are square on a
;;;  curve:
(defun Agl:QuickDrawCurveEnd (e a b sq / m sp ep u q)
  (if (and (not sq) (= "Round" (car qd:opt)))
    (progn
      (setq m  (Agl:QdMul (Agl:QdAdd a b) 0.5)
            sp (vlax-curve-getStartPoint e)
            ep (vlax-curve-getEndPoint e)
            u  (if (< (distance m sp) (distance m ep))
                 (Agl:QdMul (Agl:QuickDrawUnit (Agl:QuickDraw2d (vlax-curve-getFirstDeriv e (vlax-curve-getStartParam e)))) -1.0)
                 (Agl:QuickDrawUnit (Agl:QuickDraw2d (vlax-curve-getFirstDeriv e (vlax-curve-getEndParam e))))
               )
            q  (Agl:QdAdd m (Agl:QdMul u (/ (distance (Agl:QuickDraw2d a) (Agl:QuickDraw2d b)) 2.0)))
      )
      (entmakex (list '(0 . "LWPOLYLINE") '(100 . "AcDbEntity") (cons 8 (getvar "CLAYER")) '(100 . "AcDbPolyline")
                      '(90 . 2) '(70 . 0) (cons 38 (caddr a))
                      (list 10 (car a) (cadr a)) (cons 42 (Agl:QdHalf (Agl:QuickDraw2d a) (Agl:QuickDraw2d b) q))
                      (list 10 (car b) (cadr b)) '(42 . 0.0)
                )
      )
    )
    (entmakex (list '(0 . "LINE") (cons 8 (getvar "CLAYER")) (cons 10 a) (cons 11 b)))
  )
)

;;;  The ends of the curves a and b (WCS), the start of a with the nearest end of b:
;;;  (start-a end-a end-of-b-near-start-a other-end-of-b):
(defun Agl:QuickDrawCurveEnds (a b / ends)
  (setq ends (list (vlax-curve-getStartPoint a) (vlax-curve-getEndPoint a)
                   (vlax-curve-getStartPoint b) (vlax-curve-getEndPoint b)
             )
  )
  (if (> (distance (car ends) (caddr ends)) (distance (car ends) (cadddr ends)))
    (list (car ends) (cadr ends) (cadddr ends) (caddr ends))
    ends
  )
)

;;;  The outline between the two borders a and b of the band of the curved object e: closed,
;;;  both (the inner one an island of the hatch); open, one closed outline, the borders joined
;;;  by their ends (see Agl:QuickDrawCurveEnd, sq T: lines across) with JOIN. Returns the
;;;  outlines (enames), nil when they cannot be joined (a, b and the ends erased):
(defun Agl:QuickDrawCurveOutline (e a b sq / ends l1 l2 mark res)
  (if (vlax-curve-isClosed e)
    (list a b)
    (progn
      (setq ends (Agl:QuickDrawCurveEnds a b)
            l1   (Agl:QuickDrawCurveEnd e (car ends) (caddr ends) sq)
            l2   (Agl:QuickDrawCurveEnd e (cadr ends) (cadddr ends) sq)
            mark (entlast)
      )
      (command "_.join" a b l1 l2 "")
      (while (< 0 (logand 1 (getvar "CMDACTIVE"))) (command ""))
      ;;  JOIN made a new object (lines and arcs: a polyline), or joined them into a:
      (setq res (cond
                  ((not (eq mark (entlast))) (entlast))
                  ((entget a) a)
                )
      )
      (if (and res (entget res) (vlax-curve-isClosed res))
        (list res)
        (progn (foreach x (list res a b l1 l2) (if (and x (entget x)) (entdel x))) nil)
      )
    )
  )
)

;;;  The band of the curved object e, width w, side point p (see Agl:QuickDrawCurveBorders).
;;;  Closed: both borders, the inner one an island of the hatch. Open: one closed outline, the
;;;  borders joined by their ends (see Agl:QuickDrawCurveOutline). Returns the outlines
;;;  (enames), nil with a message when it cannot be made:
(defun Agl:QuickDrawCurveBand (e w p / brd cp res)
  (if (not (setq brd (Agl:QuickDrawCurveBorders e w p)))
    (progn
      (princ "\n--> Offset: this object cannot be offset by the width of the band, skipped.")
      nil
    )
    (progn
      ;;  Open ends: the two borders kept as the border of the band (copies, brought over the
      ;;  hatch after, see Agl:QuickDrawBorderMake), the outline joined only to be hatched:
      (if (and (= "Open" (car qd:opt)) (not (vlax-curve-isClosed e)))
        (setq cp            (append (Agl:QuickDrawOffsetCurve (car brd) 0.0) (Agl:QuickDrawOffsetCurve (cadr brd) 0.0))
              qd:borderents (append qd:borderents cp)
        )
      )
      (if (setq res (Agl:QuickDrawCurveOutline e (car brd) (cadr brd) nil))
        res
        (progn
          (foreach x cp (if (entget x) (entdel x)))
          (setq qd:borderents (vl-remove-if '(lambda (x) (member x cp)) qd:borderents))
          (princ "\n--> Offset: the borders of the band could not be joined into one closed outline, skipped.")
          nil
        )
      )
    )
  )
)

;;;  The sign of the offsets of the curve e toward the point p (UCS): 1 or -1 (as in
;;;  Agl:QuickDrawCurveBorders: the offset by w nearer to p), nil when e cannot be offset by w
;;;  on that side:
(defun Agl:QuickDrawCurveSign (e w p / a b res)
  (setq a   (Agl:QuickDrawOffsetCurve e w)
        b   (Agl:QuickDrawOffsetCurve e (- w))
        res (cond
              ((and (= 1 (length a)) (= 1 (length b)))
               (if (< (Agl:QuickDrawDistTo (car a) p) (Agl:QuickDrawDistTo (car b) p)) 1.0 -1.0)
              )
              ((and (= 1 (length a)) (not b) (< (Agl:QuickDrawDistTo (car a) p) (Agl:QuickDrawDistTo e p))) 1.0)
              ((and (= 1 (length b)) (not a) (< (Agl:QuickDrawDistTo (car b) p) (Agl:QuickDrawDistTo e p))) -1.0)
            )
  )
  (foreach x (append a b) (if (entget x) (entdel x)))
  res
)

;;;  The places across the assembly qd:layers, from its first layer: ((from to layer) ...),
;;;  the distances from the start of the first layer:
(defun Agl:QuickDrawLayersPlaces (/ cur bands)
  (setq cur 0.0)
  (foreach l qd:layers
    (setq bands (cons (list cur (+ cur (cadr l)) l) bands)
          cur   (+ cur (cadr l))
    )
  )
  (reverse bands)
)

;;;  The assembly qd:layers along the curved object e (an arc, a circle, a spline, a polyline
;;;  with arcs), side point p (UCS, nil: both sides): the first layer on e, the others toward p;
;;;  both sides: centered on e, the first layer on its left (looking along it). A curve made at
;;;  every place across it (the offsets of e, see Agl:QuickDrawOffsetCurve): each Hatch layer
;;;  is the outline between its two curves (see Agl:QuickDrawCurveOutline, its ends square),
;;;  hatched with the angle of its material (from the drawing origin with Drawing origin,
;;;  its own or that of the band);
;;;  the curves are the borders of the band (its edges, its Border lines, and the joins of its
;;;  layers, its Dividing lines: none when they are off), with lines across its ends but Open
;;;  (qd:borderents). When a layer has its own band settings or border, the lines across the
;;;  ends are those of each layer (but Open, its own or the band's), and a curve on the side
;;;  of a layer with its own border is on that border's layer key, as Agl:QdLayersBorders.
;;;  Returns ((outlines angle origin T fixed mat scale) ...) as Agl:QuickDrawLayerHatch, nil
;;;  with a message when the curves cannot be made:
(defun Agl:QuickDrawCurveLayers (e p / w k smp org pl we cums crvs ok res c a b q lst ends m sc own bk del)
  (setq w   (Agl:QuickDrawLayersWidth qd:layers)
        own (vl-some '(lambda (l) (or (nth 5 l) (nth 6 l))) qd:layers)
        pl  (Agl:QuickDrawLayersPlaces)
        ;;  The place of the far edge (the end of the last layer):
        we  (cadr (last pl))
  )
  ;;  The sign of the offsets toward the side (both sides: toward the left of e):
  (if p
    (setq k (Agl:QuickDrawCurveSign e w p))
    (setq smp (car (Agl:QuickDrawCurveSamples e))
          k   (Agl:QuickDrawCurveSign e
                                      (/ w 2.0)
                                      (append (Agl:QdAdd (car smp) (Agl:QdMul (cadr smp) (/ w 2.0)))
                                              (list (caddr (trans (vlax-curve-getStartPoint e) 0 1)))
                                      )
              )
    )
  )
  ;;  A curve at each place, one each (a place: the distance from the start of the first layer):
  (setq cums (cons 0.0 (mapcar 'cadr pl))
        ok   k
  )
  (foreach c cums
    (if (and ok (not (assoc c crvs)))
      (if (= 1 (length (setq q (Agl:QuickDrawOffsetCurve e (if p (* k c) (* k (- (/ w 2.0) c)))))))
        (setq crvs (cons (cons c (car q)) crvs))
        (progn (foreach x q (entdel x)) (setq ok nil))
      )
    )
  )
  (if (not ok)
    (progn
      (foreach x crvs (if (entget (cdr x)) (entdel (cdr x))))
      (princ "\n--> Offset: this object cannot be offset by the width of the assembly, skipped.")
      nil
    )
    (progn
      ;;  Each Hatch layer: the outline between copies of its curves:
      (foreach bd pl
        (if (= "P" (car (caddr bd)))
          (progn
            (setq a   (car (Agl:QuickDrawOffsetCurve (cdr (assoc (car bd) crvs)) 0.0))
                  b   (car (Agl:QuickDrawOffsetCurve (cdr (assoc (cadr bd) crvs)) 0.0))
                  org (= "Origin" (nth 7 (cond ((nth 5 (caddr bd))) (qd:opt))))
                  m   (caddr (caddr bd))
                  sc (if (= "1" (nth 37 m)) (* (cadr (caddr bd)) (cond ((distof (nth 38 m) 2)) (1.0))))
            )
            (if (and a b (setq q (Agl:QuickDrawCurveOutline e a b T)))
              (setq res (cons (list q 0.0 (if org '(0.0 0.0 0.0)) T org m sc) res))
              (progn
                (foreach x (list a b) (if (and x (entget x)) (entdel x)))
                (princ (strcat "\n--> Offset: a layer (" (Agl:QuickDrawLayerName (caddr bd)) ") could not be made, skipped."))
              )
            )
          )
        )
      )
      ;;  The curves, borders of the band: its edges (its Border lines) and the joins of its
      ;;  layers (its Dividing lines, qd:inner; erased when they are off, once the lines
      ;;  across the ends of the layers are made from them):
      (foreach x crvs
        (setq ;;  The key of the own border of a layer on that side (the one before it first):
              bk (if own
                   (cond
                     ((vl-some '(lambda (bd) (if (and (nth 6 (caddr bd)) (equal (cadr bd) (car x) 1e-9)) (nth 6 (caddr bd)))) pl))
                     ((vl-some '(lambda (bd) (if (and (nth 6 (caddr bd)) (equal (car bd) (car x) 1e-9)) (nth 6 (caddr bd)))) pl))
                   )
                 )
        )
        (cond
          ((or (equal (car x) 0.0 1e-9) (equal (car x) we 1e-9))
           (setq lst (cons (if bk (cons (cdr x) bk) (cdr x)) lst))
          )
          ;;  On the side of a layer with its own border:
          (bk (setq lst (cons (cons (cdr x) bk) lst)))
          (qd:inner (setq lst (cons (cons (cdr x) qd:inner) lst)))
          ((setq del (cons (cdr x) del)))
        )
      )
      ;;  The lines across the ends of an open object, but Open: across the whole band, or
      ;;  across each layer when one has its own band settings or border (on its key):
      (cond
        ((vlax-curve-isClosed e))
        (own
         (foreach bd pl
           (if (/= "Open" (car (cond ((nth 5 (caddr bd))) (qd:opt))))
             (progn
               (setq ends (Agl:QuickDrawCurveEnds (cdr (assoc (car bd) crvs)) (cdr (assoc (cadr bd) crvs)))
                     bk   (nth 6 (caddr bd))
               )
               (foreach q (list (Agl:QuickDrawCurveEnd e (car ends) (caddr ends) T) (Agl:QuickDrawCurveEnd e (cadr ends) (cadddr ends) T))
                 (setq lst (cons (if bk (cons q bk) q) lst))
               )
             )
           )
         )
        )
        ((/= "Open" (car qd:opt))
         (setq ends (Agl:QuickDrawCurveEnds (cdr (assoc 0.0 crvs)) (cdr (assoc we crvs))))
         (setq lst (cons (Agl:QuickDrawCurveEnd e (car ends) (caddr ends) T)
                         (cons (Agl:QuickDrawCurveEnd e (cadr ends) (cadddr ends) T) lst)
                   )
         )
        )
      )
      (foreach x del (if (entget x) (entdel x)))
      (setq qd:borderents (append qd:borderents lst))
      (reverse res)
    )
  )
)

;;;  Points along the curved object e for its preview: ((point normal) ...), 2D UCS, the
;;;  normal of unit length to its left, 64 intervals of equal length:
(defun Agl:QuickDrawCurveSamples (e / len n i par p dv u res)
  (setq len (vlax-curve-getDistAtParam e (vlax-curve-getEndParam e))
        n   64
        i   0
  )
  (repeat (1+ n)
    (setq par (if (= i n)
                (vlax-curve-getEndParam e)
                (cond ((vlax-curve-getParamAtDist e (* len (/ i (float n))))) ((vlax-curve-getEndParam e)))
              )
          p   (Agl:QuickDraw2d (trans (vlax-curve-getPointAtParam e par) 0 1))
          dv  (Agl:QuickDraw2d (trans (vlax-curve-getFirstDeriv e par) 0 1 t))
          i   (1+ i)
    )
    (if (< 1e-12 (distance '(0.0 0.0) dv))
      (setq u   (Agl:QuickDrawUnit dv)
            res (cons (list p (list (- (cadr u)) (car u))) res)
      )
    )
  )
  (reverse res)
)

;;;  Draw a polyline of the points pts as temporary vectors:
(defun Agl:QuickDrawGrLine (pts)
  (mapcar '(lambda (a b) (grdraw a b -1 0)) pts (cdr pts))
)

;;;  Preview of the band of the object e, width w, for the cursor at p (UCS): its borders on the
;;;  side of p (temporary vectors, the object highlighted; e nil: the line of Linear drawn).
;;;  st: its straight segments (see Agl:QuickDrawStraight), else smp: the samples of the curve
;;;  (see Agl:QuickDrawCurveSamples), the far border drawn from them (an assembly: the joins of
;;;  its layers too):
(defun Agl:QuickDrawSidePreview (e st smp w p / near nd k far pl)
  (redraw)
  (if e (redraw e 3) (mapcar '(lambda (a b) (grdraw a b -1 1)) (car st) (cdr (car st))))
  (setq p (Agl:QuickDraw2d p))
  (if st
    ;;  The band with its ends, corners and joints:
    (Agl:QuickDrawGrBand (car st) (cadr st) w (Agl:QuickDrawSideJus (car st) (cadr st) p) qd:opt)
    (if smp
      (progn
        ;;  The side of p from the sample nearest to it:
        (foreach x smp
          (if (or (not nd) (< (distance p (car x)) nd)) (setq nd (distance p (car x)) near x))
        )
        (setq k   (if (< 0.0 (+ (* (- (car p) (car (car near))) (car (cadr near)))
                                (* (- (cadr p) (cadr (car near))) (cadr (cadr near)))
                             )
                      )
                    1.0
                    -1.0
                  )
              far (mapcar '(lambda (x) (mapcar '+ (car x) (mapcar '(lambda (c) (* k w c)) (cadr x)))) smp)
        )
        (Agl:QuickDrawGrLine far)
        ;;  The joins of the layers of an assembly:
        (if qd:layers
          (foreach bd (cdr (Agl:QuickDrawLayersPlaces))
            (Agl:QuickDrawGrLine (mapcar '(lambda (x) (mapcar '+ (car x) (mapcar '(lambda (c) (* k (car bd) c)) (cadr x)))) smp))
          )
        )
        (if (not (vlax-curve-isClosed e))
          (progn
            (grdraw (car (car smp)) (car far) -1 0)
            (grdraw (car (last smp)) (last far) -1 0)
          )
        )
      )
    )
  )
)

;;;  Ask the side of the band of the object e, width w, as OFFSET does: the band is previewed
;;;  on the side of the cursor while it moves (see Agl:QuickDrawSidePreview); a click picks
;;;  that side, Enter, Space, a right click or B (Both sides) centers the band on the object.
;;;  Returns the point picked (UCS), nil for both sides:
(defun Agl:QuickDrawAskSide (e w / st smp g res done)
  (setq st  (Agl:QuickDrawStraight e)
        smp (if (not st) (Agl:QuickDrawCurveSamples e))
  )
  (redraw e 3)
  (princ "\nSpecify point on side to offset or [Both sides] <Both sides>: ")
  (while (not done)
    (setq g (grread t 15 0))
    (cond
      ((= 5 (car g)) (Agl:QuickDrawSidePreview e st smp w (cadr g)))
      ((= 3 (car g)) (setq res (cadr g) done t))
      ((= 2 (car g)) (if (member (cadr g) '(13 32 66 98)) (setq done t)))
      ((member (car g) '(11 25)) (setq done t))
    )
  )
  (redraw)
  (redraw e 4)
  res
)

;;;  The band of the object o, width w, side point side (see Agl:QuickDrawAskSide), made now
;;;  (its outlines shown before the next object is picked): ((outlines angle origin) ...), see
;;;  Agl:QuickDrawOffsetBands. An assembly (qd:layers): its layers from the object toward the
;;;  side (see Agl:QuickDrawLayersBand, Agl:QuickDrawCurveLayers):
(defun Agl:QuickDrawOffsetOne (o w side off aln sf / st q org)
  (setq org (= "Origin" (nth 7 qd:opt)))
  (cond
    ;;  Straight segments: the bands of Linear, justified to the side picked, the origin
    ;;  offsets scaled as there:
    ((setq st (Agl:QuickDrawStraight o))
     (Agl:QuickDrawSegs (car st)
                        (cadr st)
                        w
                        (Agl:QuickDrawSideJus (car st) (cadr st) side)
                        (if sf (* off w sf) off)
                        (if sf (* aln w sf) aln)
                        (cond ((caddr st)) (0.0))
     )
    )
    ;;  A curve, an assembly: its layers:
    (qd:layers (Agl:QuickDrawCurveLayers o side))
    ;;  A curve: one outline (an outline to hatch only with Open ends), the angle of the
    ;;  material, the drawing origin with Drawing origin:
    ((setq q (Agl:QuickDrawCurveBand o w side))
     (list (list q
                 0.0
                 (if org '(0.0 0.0 0.0))
                 (and (= "Open" (car qd:opt)) (not (vlax-curve-isClosed o)))
                 org
           )
     )
    )
  )
)

;;;  Offset: the bands of the objects selected before the command (PICKFIRST), else of the
;;;  objects picked one by one (the width can be changed at each pick; an assembly: its layers
;;;  flipped), each with the side of its band (see Agl:QuickDrawAskSide), made as soon as its
;;;  side is picked. The parameters are those of Agl:QuickDrawLinear (its justification is not
;;;  used: the side is picked). Returns ((outlines angle origin) ...): for an object made of
;;;  straight segments, one outline per segment as Linear (see Agl:QuickDrawSegs); for a curved
;;;  one, its outlines, the angle 0.0 (the angle of the material) and no origin. Sets qd:width
;;;  (local of Agl:QuickDraw) to the width used:
(defun Agl:QuickDrawOffsetBands (wid jus off aln sf / ss w objs p q segs)
  ;;  The objects selected before the command, read before any prompt (an assembly: the width
  ;;  of its layers):
  (setq ss (ssget "_I" (list (cons 0 *qd:offsettypes*)))
        w  (car (Agl:QuickDrawWidthJus (if qd:layers (rtos (Agl:QuickDrawLayersWidth qd:layers) 2 8) wid) "Center"))
  )
  (sssetfirst nil nil)
  (setvar "ERRNO" 0)
  (if (not qd:opt) (setq qd:opt (Agl:QuickDrawBandDefaults)))
  (if ss
    (foreach e (Agl:QuickDrawSsList ss)
      (if w (setq segs (append segs (Agl:QuickDrawOffsetOne e w (Agl:QuickDrawAskSide e w) off aln sf))))
    )
    ;;  The objects picked one by one, each with its side, or a width for the next ones:
    (while (and w
                (progn
                  (initget (if qd:layers "Flip Ends Corners" "Width Ends Corners"))
                  (setq p (entsel (strcat (if qd:layers
                                            "\nSelect an object to offset or [Flip/Ends/Corners] <done, assembly "
                                            "\nSelect an object to offset or [Width/Ends/Corners] <done, width "
                                          )
                                          (rtos w)
                                          ", "
                                          (car qd:opt)
                                          ", "
                                          (nth 3 qd:opt)
                                          ">: "
                                  )
                          )
                  )
                  (or p (= 7 (getvar "ERRNO")))
                )
           )
      (cond
        ((= "Ends" p) (Agl:QuickDrawAskEnds))
        ((= "Corners" p) (Agl:QuickDrawAskCorners))
        ((= "Flip" p)
         (setq qd:layers (reverse qd:layers))
         (princ (strcat "\nLayers flipped: " (Agl:QuickDrawLayerName (car qd:layers)) " first, on the object."))
        )
        ((= "Width" p)
         (initget 6)
         (if (setq q (getdist (strcat "\nWidth <" (rtos w) ">: ")))
           (progn (setq w q) (setenv "DynalispQuickDrawWidth" (rtos w 2 8)))
         )
        )
        ((null p) (setvar "ERRNO" 0))
        ((not (wcmatch (cdr (assoc 0 (entget (car p)))) *qd:offsettypes*))
         (princ "\nNot a line, polyline, circle, arc, ellipse or spline.")
        )
        ((member (car p) objs) (princ "\nAlready selected."))
        ;;  Its band made now, shown while the next object is picked:
        (T
         (setq objs (cons (car p) objs)
               segs (append segs (Agl:QuickDrawOffsetOne (car p) w (Agl:QuickDrawAskSide (car p) w) off aln sf))
         )
        )
      )
    )
  )
  (setq qd:width w)
  segs
)

;;-------------------------=={ Draw }==------------------------;;

;;;  Pick, Select and Replace hatch areas that already have their outlines: the border of the
;;;  preset is never added there, the user is asked whether it replaces the existing border
;;;  (No by default). T when it does; nil when the material mat has no border (31, No border):
(defun Agl:QuickDrawBorderAsk (mat)
  (and (/= "1" (nth 31 mat))
       (progn
         (initget "Yes No")
         (= "Yes" (getkword "\nReplace the existing border with the border of the preset? [Yes/No] <No>: "))
       )
  )
)

;;;  T when the entity e is on a locked layer:
(defun Agl:QuickDrawLocked-p (e)
  (= 4 (logand 4 (cond ((cdr (assoc 70 (tblsearch "LAYER" (cdr (assoc 8 (entget e))))))) (0))))
)

;;;  Points of the curve e to check it against an outline: its ends and points between them
;;;  (a polyline: each vertex and the middle of each segment; a line: its ends and middle):
(defun Agl:QuickDrawCurvePts (e / s f n typ i res)
  (setq s   (vlax-curve-getStartParam e)
        f   (vlax-curve-getEndParam e)
        typ (cdr (assoc 0 (entget e)))
        n   (cond
              ((= "LINE" typ) 2)
              ((wcmatch typ "*POLYLINE") (* 2 (max 1 (fix (+ 0.5 (- f s))))))
              (16)
            )
        i   -1
  )
  (while (<= (setq i (1+ i)) n)
    (setq res (cons (vlax-curve-getPointAtParam e (+ s (* i (/ (- f s) n)))) res))
  )
  (vl-remove nil res)
)

;;;  The existing border of the closed outlines outs: the curves of the space shown that lie on
;;;  them all along (every point of Agl:QuickDrawCurvePts within a tolerance of one of them),
;;;  outs excepted, on a layer not locked. A curve that goes past the outlines (a long line of
;;;  which only a part is the border) is not part of it. Looked for in the box of outs on the
;;;  screen (crossing polygon), where Pick and Replace pick them:
(defun Agl:QuickDrawBorderOld (outs / lo hi a b fuz ss res)
  (foreach o outs
    (if (not (vl-catch-all-error-p (vl-catch-all-apply 'vla-GetBoundingBox (list (vlax-ename->vla-object o) 'a 'b))))
      (setq a  (vlax-safearray->list a)
            b  (vlax-safearray->list b)
            lo (if lo (mapcar 'min lo a) a)
            hi (if hi (mapcar 'max hi b) b)
      )
    )
  )
  (if lo
    (progn
      (setq fuz (max 1e-8 (* 1e-5 (distance lo hi)))
            lo  (mapcar '(lambda (x) (- x (* 10.0 fuz))) lo)
            hi  (mapcar '(lambda (x) (+ x (* 10.0 fuz))) hi)
            ss  (ssget "_CP"
                       (mapcar '(lambda (p) (trans p 0 1))
                               (list (list (car lo) (cadr lo) (caddr lo))
                                     (list (car hi) (cadr lo) (caddr lo))
                                     (list (car hi) (cadr hi) (caddr lo))
                                     (list (car lo) (cadr hi) (caddr lo))
                               )
                       )
                       '((0 . "LINE,ARC,CIRCLE,ELLIPSE,LWPOLYLINE,POLYLINE,SPLINE"))
                )
      )
      (foreach e (Agl:QuickDrawSsList ss)
        (if (and (not (member e outs))
                 (not (Agl:QuickDrawLocked-p e))
                 (vl-every '(lambda (p)
                              (vl-some '(lambda (o) (< (distance p (vlax-curve-getClosestPointTo o p)) fuz)) outs)
                            )
                           (Agl:QuickDrawCurvePts e)
                 )
            )
          (setq res (cons e res))
        )
      )
    )
  )
  res
)

;;;  Erase the entities ents (the existing border replaced), with a message:
(defun Agl:QuickDrawBorderErase (ents)
  (foreach e ents (entdel e))
  (if ents (princ (strcat "\n" (itoa (length ents)) " object(s) of the existing border erased.")))
)

;;;  Select, the border replaced: each object selected (outs) replaced by a copy of itself, a
;;;  new object, so that Auto-phase gives it the active phase as it does every object made;
;;;  returns the copies. An object on a locked layer is kept as it is:
(defun Agl:QuickDrawBorderRenew (outs / c res)
  (foreach e outs
    (if (and (not (Agl:QuickDrawLocked-p e))
             (not (vl-catch-all-error-p (setq c (vl-catch-all-apply 'vla-Copy (list (vlax-ename->vla-object e))))))
        )
      (progn
        (entdel e)
        (setq res (cons (vlax-vla-object->ename c) res))
      )
      (setq res (cons e res))
    )
  )
  (reverse res)
)

;;;  Replace, the border replaced: each hatch of hatches gets a new boundary (polylines, recreate
;;;  Boundary of -HATCHEDIT, an associative hatch disassociated first), associated with it when
;;;  the material mat is associative (30); the objects of the existing border are erased (see
;;;  Agl:QuickDrawBorderOld) and the new boundary gets the border of mat (its layer key and its
;;;  properties), over the hatch. A new object: Auto-phase gives it the active phase:
(defun Agl:QuickDrawReplaceBorder (mat hatches / mark outs n)
  (setq mark (entlast))
  (foreach h hatches
    (if (= 1 (cdr (assoc 71 (entget h))))
      (progn
        (command "_.-hatchedit" h "_di")
        (setq n 0)
        (while (and (< 0 (logand 1 (getvar "CMDACTIVE"))) (< (setq n (1+ n)) 10)) (command ""))
      )
    )
    (command "_.-hatchedit" h "_b" "_p")
    (if (< 0 (logand 1 (getvar "CMDACTIVE"))) (command (if (= "1" (nth 30 mat)) "_y" "_n")))
    (setq n 0)
    (while (and (< 0 (logand 1 (getvar "CMDACTIVE"))) (< (setq n (1+ n)) 10)) (command ""))
  )
  (setq outs (vl-remove-if-not 'Remote>>Agl:MaterialClosed-p (Agl:QuickDrawAfter mark)))
  (if outs
    (progn
      (Agl:QuickDrawBorderErase (Agl:QuickDrawBorderOld outs))
      (foreach e outs
        (Remote>>Agl:LayerKeyApply e (nth 7 mat))
        (Remote>>Agl:MaterialProps e mat 'border)
      )
    )
    (princ "\nNo border made: the boundary of the hatches could not be recreated.")
  )
)

;;;  T when the material mat makes no hatch (No hatch, or a hatch preset without pattern):
(defun Agl:QuickDrawNoHatchMat-p (mat)
  (or (= "1" (nth *mt:nohatch* mat)) (= "" (cond ((nth 3 mat)) (""))))
)

;;;  Pick internal points: the hatch made as the HATCH command of AutoCAD makes it, the points
;;;  picked in -HATCH itself (see Remote>>Agl:MaterialHatchAt), so the area and its islands are
;;;  those AutoCAD finds, in one hatch (the boundaries -BOUNDARY made were hatched together as
;;;  selected objects, which filled the wrong rings when it traced objects hidden by a layer
;;;  turned off). No border is added; when the preset has one, the user is asked whether it
;;;  replaces the existing border (Agl:QuickDrawReplaceBorder, as for Replace: the boundary of
;;;  the hatch recreated, the curves under it erased). A material without hatch keeps the
;;;  outlines of -BOUNDARY (Agl:QuickDrawOutlines), its region:
(defun Agl:QuickDrawPick (mat / mark hs)
  (princ (strcat "\nQuick Draw - " (cadr (assoc "Pick" *qd:modes*)) ":"))
  (setq mark (entlast))
  (Remote>>Agl:MaterialHatchAt (Remote>>Agl:ListSubst mat 31 "1") 'pick 0.0)
  (setq hs (vl-remove-if-not '(lambda (e) (= "HATCH" (cdr (assoc 0 (entget e))))) (Agl:QuickDrawAfter mark)))
  (cond
    ((not hs) (princ "\nNo area hatched."))
    ((Agl:QuickDrawBorderAsk mat) (Agl:QuickDrawReplaceBorder mat hs))
  )
)

;;;  Replace: the hatches selected before the command (PICKFIRST), else those selected now (not
;;;  on a locked layer), get the hatch of the material mat (see Remote>>Agl:MaterialReplace):
;;;  their boundary is kept, the border of the preset is not added; when the preset has one,
;;;  the user is asked whether it replaces the existing border (Agl:QuickDrawReplaceBorder):
(defun Agl:QuickDrawReplace (mat / ss done bad)
  (setq ss  (cond
              ((ssget "_I" '((0 . "HATCH"))))
              (T
               (princ "\nSelect the hatches to replace:")
               (ssget "_:L" '((0 . "HATCH")))
              )
            )
        bad 0
  )
  (sssetfirst nil nil)
  (if ss
    (progn
      (foreach e (Agl:QuickDrawSsList ss)
        (if (Remote>>Agl:MaterialReplace mat e) (setq done (cons e done)) (setq bad (1+ bad)))
      )
      (princ (strcat "\n" (itoa (length done)) " hatch(es) replaced" (if (< 0 bad) (strcat ", " (itoa bad) " not replaced") "") "."))
      (if (and done (Agl:QuickDrawBorderAsk mat)) (Agl:QuickDrawReplaceBorder mat (reverse done)))
    )
    (princ "\nNo hatch selected.")
  )
)

;;;  Make the outlines with the method mode (asked when it is not a method of *qd:modes*), then
;;;  hatch them with the material mat (see Remote>>Agl:MaterialHatch). The behaviors of the
;;;  material give the band of Linear (width and justify, see Agl:QuickDrawLinear, each
;;;  segment hatched along its angle) and the sides of Polygon:
(defun Agl:QuickDraw (mat mode / *error* doc lyr out bad segs mt:keepouts mt:scale mt:origin qd:width qd:opt
                    qd:borders qd:borderents qd:layers qd:inner scl m lk:ask lk:asked
                   )

  ;;; Escape or an error: the layer and the undo mark of Agl:QuickDraw given back, the message
  ;;; said unless the user cancelled.
  (defun *error* (msg)
    (redraw)
    (if lyr (setvar "CLAYER" lyr))
    (vla-EndUndoMark doc)
    (if (not (wcmatch (strcase msg) "*BREAK*,*CANCEL*,*QUIT*,*EXIT*"))
      (princ (strcat "\nError: " msg))
    )
    (princ)
  )
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (vla-StartUndoMark doc)
  (if (not (assoc mode *qd:modes*)) (setq mode (Agl:QuickDrawAsk)))
  ;;  A layer it draws on that is off or frozen: asked before turning it on, or another phase
  ;;  picked (see Remote>>Agl:LayerKeyAskHidden). Its layers asked first, before anything is
  ;;  drawn (and before the current layer is kept, so a phase picked keeps its layer): that of
  ;;  the hatch (not for Linear and Offset: an assembly has the keys of its layers, asked as
  ;;  they are drawn), that of the outlines (not for Replace and Pick, which make none, but
  ;;  for Pick without hatch):
  (setq lk:ask T)
  (foreach k (list (if (and (not (Agl:QuickDrawNoHatchMat-p mat)) (not (member mode '("Linear" "Offset")))) (nth 8 mat))
                   (if (or (not (member mode '("Replace" "Pick"))) (and (= "Pick" mode) (Agl:QuickDrawNoHatchMat-p mat)))
                     (nth 7 mat)
                   )
             )
    (if (and k (/= "" k)) (Remote>>Agl:LayerKeyLayer k))
  )

  (cond
    ;;  Replace: no outline, the hatches selected get the hatch of the material:
    ((= "Replace" mode) (Agl:QuickDrawReplace mat))
    ;;  Pick, the material hatched: the internal points picked in -HATCH itself:
    ((and (= "Pick" mode) (not (Agl:QuickDrawNoHatchMat-p mat))) (Agl:QuickDrawPick mat))
    (T
      ;;  Make the outlines on the layer of the outline layer key (created if missing, see Agl-LayerKeys):
      (setq lyr (getvar "CLAYER"))
      (vl-catch-all-apply 'setvar (list "CLAYER" (Remote>>Agl:LayerKeyLayer (nth 7 mat))))
      (princ (strcat "\nQuick Draw - " (cadr (assoc mode *qd:modes*)) ":"))
      ;;  Linear and Offset: the bands of a line drawn / of existing objects, with the same
      ;;  behaviors (width, justify, origin, scale from the width):
      (if (member mode '("Linear" "Offset"))
        (setq qd:opt    (Agl:QuickDrawBandOpts mat)
              ;;  The layers of its assembly (nil: one band):
              qd:layers (Agl:QuickDrawLayersGet mat)
              ;;  Its Dividing lines (nil: none):
              qd:inner  (if qd:layers (Agl:QuickDrawInner mat))
              segs      ((if (= "Linear" mode) Agl:QuickDrawLinear Agl:QuickDrawOffsetBands)
                     (cond ((nth 34 mat)) (""))
                     (cond ((nth 35 mat)) ("Center"))
                     (cond ((distof (cond ((nth 40 mat)) ("")) 2)) (0.0))
                     (cond ((distof (cond ((nth 46 mat)) ("")) 2)) (0.0))
                     (if (= "1" (nth 37 mat)) (cond ((distof (cond ((nth 38 mat)) ("")) 2)) (1.0)))
                   )
        )
        (setq out (Agl:QuickDrawOutlines mode (cond ((nth 36 mat)) ("")) (Agl:QuickDrawGap mat)))
      )
      (setvar "CLAYER" lyr)
      (setq lyr nil)

      ;;  Only closed curves can be hatched (drawn ones that are open are erased, selected ones are kept):
      (foreach e out
        (if (not (Remote>>Agl:MaterialClosed-p e))
          (progn
            (setq bad t
                  out (vl-remove e out)
            )
            (if (/= "Select" mode) (entdel e))
          )
        )
      )
      (if bad (alert "\nError: only closed outlines can be hatched (open ones were skipped)"))
      ;;  Pick (a material without hatch: Agl:QuickDrawPick hatches the others) and Select
      ;;  hatch areas already drawn: the border of the preset is not added
      ;;  (No border: the boundaries of Pick erased once hatched, the objects selected left as
      ;;  they are), unless the user says it replaces the existing border (Agl:QuickDrawBorderAsk):
      ;;  then the existing border is erased (Pick: the curves on the boundaries, see
      ;;  Agl:QuickDrawBorderOld; Select: the objects selected, replaced by copies of themselves)
      ;;  and the outlines, new objects, get the border of the preset (and the active phase
      ;;  from Auto-phase, as every object made):
      (if (and out (member mode '("Pick" "Select")))
        (cond
          ((not (Agl:QuickDrawBorderAsk mat)) (setq mat (Remote>>Agl:ListSubst mat 31 "1")))
          ((= "Pick" mode) (Agl:QuickDrawBorderErase (Agl:QuickDrawBorderOld out)))
          ((setq out (Agl:QuickDrawBorderRenew out)))
        )
      )
      ;;  The objects selected by the user are kept with a material without border:
      (setq mt:keepouts (= "Select" mode))
      (cond
        ;;  Linear and Offset: each segment hatched along its angle (a curved band of Offset:
        ;;  its outlines, the angle of the material):
        ((member mode '("Linear" "Offset"))
         (if segs
           (progn
             ;;  The behaviors of Linear: the hatch scale from the width (width x factor, in place
             ;;  of the scales of the material), the hatch origin on the line:
             (setq scl (if (and (= "1" (nth 37 mat)) qd:width)
                         (* qd:width (cond ((distof (cond ((nth 38 mat)) ("")) 2)) (1.0)))
                       )
             )
             ;;  Each outline: its origin (fixed: the drawing origin; else on the line when the
             ;;  preset says so); an outline to hatch only (temp) hatched as with No border:
             ;;  erased once hatched, the border made apart, over the hatches. A layer of an
             ;;  assembly: its material and its scale (see Agl:QuickDrawLayerHatch), its
             ;;  hatches carrying its assembly and its number in it (mt:tag, see
             ;;  Remote>>Agl:MaterialTagSet):
             (foreach s segs
               (setq m         (cond ((nth 5 s)) (mat))
                     mt:scale  (if (nth 5 s) (nth 6 s) scl)
                     mt:origin (cond ((nth 4 s) (caddr s)) ((= "1" (nth 39 m)) (caddr s)))
               )
               ((lambda (mt:tag)
                  (Remote>>Agl:MaterialHatchAt (if (nth 3 s) (Remote>>Agl:ListSubst m 31 "1") m)
                                               (if (listp (car s)) (car s) (list (car s)))
                                               (cadr s)
                  )
                )
                 (append mt:tag
                         (if (nth 7 s)
                           (list (cons "Assembly" (if (not (vl-string-search ":" (cond ((nth *mt:layerscol* mat)) ("")))) (nth *mt:layerscol* mat)))
                                 (cons "Layer" (itoa (nth 7 s)))
                           )
                         )
                 )
               )
             )
             (Agl:QuickDrawBorderMake mat)
           )
           (princ (if (= "Linear" mode) "\nNo line drawn." "\nNo object offset."))
         )
        )
        (out (Remote>>Agl:MaterialHatch mat out))
        ((princ "\nNo outline to hatch."))
      )
    )
  )
  (vla-EndUndoMark doc)
  (princ)
)

;;;  Draw a preset: its material gives the hatch (the hatch preset of its view, Cut or
;;;  Surface), the preset how it is drawn and its border (its behaviors and border settings,
;;;  put in the columns of the material). What it draws carries its material, the tool and
;;;  the preset (mt:tag, see Remote>>Agl:MaterialTagSet):
(defun Agl:QuickDrawRun (rec / mat mt:tag)
  (if (setq mat (Remote>>Agl:MaterialGetAs (nth 3 rec) (nth *qd:view* rec)))
    (progn
      (setq mt:tag (list (cons "Tool" "QuickDraw") (cons "Preset" (car rec))))
      (Agl:QuickDrawRecentAdd (car rec))
      (setq mat (Agl:QuickDrawMat mat rec))
      (Agl:QuickDraw mat (cond ((nth 33 mat)) ("")))
    )
    (alert (strcat "\nError: the material of the preset \""
                   (nth 2 rec)
                   "\" no longer exists ("
                   (nth 3 rec)
                   ").\nPick another one in Agl-QuickDraw."
           )
    )
  )
)

;;;  The presets drawn last, the last one first (their ids, 12 at most), for the Recent group
;;;  of the gallery: kept on the blackboard, so every drawing of the session shares them:
(defun Agl:QuickDrawRecent ()
  (vl-bb-ref '*qd:recent*)
)

;;; Put the preset id first in the recent presets of Quick Draw (*qd:recent*, kept on the
;;; blackboard for every drawing), twelve at most.
(defun Agl:QuickDrawRecentAdd (id / l u res)
  (setq u (strcase id)
        l (cons id (vl-remove-if '(lambda (x) (= u (strcase x))) (Agl:QuickDrawRecent)))
  )
  (while (and l (< (length res) 12))
    (setq res (cons (car l) res)
          l   (cdr l)
    )
  )
  (vl-bb-set '*qd:recent* (reverse res))
)

;;-------------------------=={ Presets }==------------------------;;

;;  A preset is a list of strings (see Remote\Agl-Presets.lsp for the preset engine):
;;  (id group name material method override width justify sides scale-width width-factor
;;   origin-on-line origin-offset gap gap-on gap-metric origin-along
;;   outline-key border-settings... no-border
;;   ends extension end-angle corners miter-limit lap joints hatch assembly-on assembly
;;   ends-on corners-on band-on)
;;  id is the id of a default preset (e.g. "qd-Demolition", run by Pst-QuickDrawDemolition), or
;;  a custom id (cu-...). material is the id of a material (see Remote\Agl-Materials.lsp), so
;;  several presets can share it (e.g. QD-BRICK and PL-BRICK). The behaviors (method, then
;;  the columns after override, see *qd:behaviors*) are those of the preset: override is always
;;  "1" (a preset of an older file with "0", drawn with the behaviors of its material, gets
;;  them, see Agl:QuickDrawFix). The border (outline-key, its optional settings, no-border,
;;  index 17 to 28: the values of the border columns of a material, see *mt:bordertiles*) is
;;  that of the preset too; a preset of an older file, without it, gets the border of its
;;  material.
;;  The assembly (Linear, Offset): on/off, then the id of its assembly preset (index 38, picked
;;  in the list beside Assembly; the layers of an older file, see Agl:QuickDrawAsmMigrate).
;;  The presets are saved to Res\QuickDraw.csv (spec in Remote\Agl-QuickDrawPresets.lsp).

;;  Material behaviors of a preset: tile of the Quick Draw window and index of its value in a
;;  preset (the index in a material: *mt:behaviortiles* of Remote\Agl-Materials.lsp):
(setq *qd:behaviors* '(("mth" . 4) ("mwd" . 6) ("mjs" . 7) ("msd" . 8) ("msw" . 9) ("mfc" . 10)
                       ("mor" . 11) ("mof" . 12) ("mgp" . 13) ("mgo" . 14) ("moa" . 16)
                       ;;  The bands of Linear and Offset (after the border): ends, extension, end
                       ;;  angle, corners, miter limit, lap, joints, hatch:
                       ("men" . 29) ("mex" . 30) ("mea" . 31) ("mco" . 32) ("mml" . 33) ("mlt" . 34)
                       ("mjo" . 35) ("mht" . 36)
                       ;;  The assembly of Linear (its layers: *qd:layerscol*):
                       ("mas" . 37)
                       ;;  Their own ends and corners (off: the defaults, see Agl:QuickDrawBandOpts):
                       ("meo" . 39) ("mcn" . 40)
                      )
)

;;  The assembly preset of a preset (its id, see Agl:QuickDrawAsmLayers):
(setq *qd:layerscol* 38)

;;  Custom band settings (Behaviors box): on, the bands of Linear and Offset are drawn with the
;;  hatch alignment, ends, corners, hatch scale and origin of the Band Settings
;;  window; off, with the defaults (Line, Square, Mitered, the scales of the material, the
;;  drawing origin), the values of the window kept for when it is on again (see
;;  Agl:QuickDrawMat). Ends-on and corners-on (39, 40) follow it. An assembly is drawn with
;;  the band settings of each layer: it is greyed out while Assembly is checked. A preset of an
;;  older file, without it, gets it on when its band was not the defaults (Agl:QuickDrawFix):
(setq *qd:bandon* 41)

;;  The border of a preset: its columns from 17 (the layer key, then its optional settings,
;;  see Remote>>Agl:MaterialBorderTiles), No border at 28:
(setq *qd:border* 17
      *qd:noborder* 28
)

;;  The hatch of a preset (Has a hatch, its Hatch Settings window): its columns from 42 (the
;;  layer key, "": the hatch layer key of its material, then the properties of the key it
;;  overrides, see *mt:hatchtiles*), No hatch at 53 ("1": the outline only, kept as the
;;  border). An assembly has the hatches of its layers: Has a hatch is greyed out:
(setq *qd:hatch* 42
      *qd:nohatch* 53
)

;;  The view of a preset (54): the hatch preset of its material it is drawn with, "Cut" (in
;;  section) or "Surface" (in elevation, its Cut when its material has none), see
;;  Remote>>Agl:MaterialView. The layers of an assembly are always drawn with their Cut (a band
;;  of layers is a section): the View list is greyed out while Assembly is checked:
(setq *qd:view* 54)

;;  The hatch of a preset of an older file, without it: the key of its material, the
;;  properties of the material, a hatch:
(setq *qd:hatchnew* (append '("") (Agl:LM:sublst *mt:new* 12 10) '("0")))

;;  The defaults of a new preset (its behaviors and border), the material of a preset whose
;;  material no longer exists:
(setq *qd:matnew* *mt:new*)

;;;  The material mat with the behaviors and the border of the preset r in its columns, its
;;;  band as it is drawn: its own while Custom band settings is on (its ends and corners on, 61
;;;  and 62), else the defaults (hatch along the line, ends and corners off, see
;;;  Agl:QuickDrawBandOpts; the scales of the material and the drawing origin: Scale by
;;;  width and Origin on line off). An assembly has the defaults: its layers have their own
;;;  band settings (see Agl:QuickDrawLayerPivot). The justification (the line drawn, 35) is
;;;  the preset's, whatever Custom band settings is, an assembly's included. An assembly has
;;;  no border of the preset either: its border is the Border lines of its assembly preset
;;;  (see Agl:QuickDrawAsmBorder), its layers have their own (Has a border of the Assembly
;;;  Presets window). The hatch of the preset (its key
;;;  and the properties it overrides, see Remote>>Agl:MaterialHatchOver) goes in the hatch
;;;  columns of mat (not for Replace hatches, which gives its material as it is: Has a hatch
;;;  is greyed out), No hatch in its column *mt:nohatch* (never for Replace hatches, nor for an
;;;  assembly: its layers have their own hatch, see Agl:QuickDrawLayersGet):
(defun Agl:QuickDrawMat (mat r / asm on)
  (setq asm (and (member (nth 4 r) '("Linear" "Offset" "")) (= "1" (nth 37 r)))
        on  (and (not asm) (= "1" (nth *qd:bandon* r)))
        mat (Agl:QuickDrawMatRaw mat r)
        mat (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst mat 61 (if on "1" "0")) 62 (if on "1" "0"))
        mat (if (= "Replace" (nth 4 r)) mat (Remote>>Agl:MaterialHatchOver mat (Agl:QuickDrawHatchOf r)))
        mat (Remote>>Agl:MaterialNoHatch mat (and (not asm) (Agl:QuickDrawNoHatch-p r)))
  )
  (if asm (setq mat (Agl:QuickDrawAsmBorder mat (car (Agl:QuickDrawAsmLines (nth *qd:layerscol* r))))))
  (if on
    mat
    (progn
      (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst mat 58 "Line") 37 "0") 39 "0")
    )
  )
)

;;;  The material mat of an assembly with its Border lines b (see Remote>>Agl:MaterialLines) as
;;;  its border: their layer key (7) and the properties they override (12 to 21, see
;;;  *mt:bordertiles*), No border (31) when they are off (or have no key):
(defun Agl:QuickDrawAsmBorder (mat b / i)
  (if (and (= "1" (car b)) (/= "" (cadr b)))
    (progn
      (setq mat (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst mat 31 "0") 7 (cadr b))
            i   12
      )
      (foreach v (cddr b)
        (setq mat (Remote>>Agl:ListSubst mat i v)
              i   (1+ i)
        )
      )
      mat
    )
    (Remote>>Agl:ListSubst mat 31 "1")
  )
)

;;;  The Dividing lines of the assembly of the material mat (its column *mt:layerscol*, see
;;;  Agl:QuickDrawAsmLines) as the border of a layer (see Agl:QuickDrawLayerBorder), nil when
;;;  they are off: the lines between its layers, unless a layer has its own border there:
(defun Agl:QuickDrawInner (mat)
  (Agl:QuickDrawLayerBorder (cadr (Agl:QuickDrawAsmLines (nth *mt:layerscol* mat))))
)

;;;  The hatch of the preset r: its key and the properties it overrides (11 values, see
;;;  *mt:hatchtiles*), nil for a preset without its hatch columns:
(defun Agl:QuickDrawHatchOf (r)
  (if (nth *qd:nohatch* r) (Agl:LM:sublst r *qd:hatch* 11))
)

;;;  T when the preset r is drawn without hatch (No hatch, not Replace hatches):
(defun Agl:QuickDrawNoHatch-p (r)
  (and (= "1" (nth *qd:nohatch* r)) (/= "Replace" (nth 4 r)))
)

;;;  The material mat with the behaviors and the border of the preset r in its columns, as
;;;  they are stored (the values of the Band Settings window even while it is off):
(defun Agl:QuickDrawMatRaw (mat r)
  (foreach x *qd:behaviors*
    (setq mat (Remote>>Agl:ListSubst mat (cdr (assoc (car x) *mt:behaviortiles*)) (nth (cdr x) r)))
  )
  (setq mat (Remote>>Agl:ListSubst mat *mt:layerscol* (nth *qd:layerscol* r)))
  (Remote>>Agl:MaterialBorderPut mat r *qd:border* *qd:noborder*)
)

;;;  The preset r with the behaviors and the border of the material mat:
(defun Agl:QuickDrawFrom (r mat)
  (foreach x *qd:behaviors*
    (setq r (Remote>>Agl:ListSubst r (cdr x) (nth (cdr (assoc (car x) *mt:behaviortiles*)) mat)))
  )
  (setq r (Remote>>Agl:ListSubst r *qd:layerscol* (nth *mt:layerscol* mat)))
  (Remote>>Agl:MaterialBorderOf r mat *qd:border* *qd:noborder*)
)

;;;  The preset r with behaviors of its own (ovr T), those of the material mat (nil: the
;;;  defaults of a new preset), Override "1"; ovr nil: its behaviors emptied, Override "0":
(defun Agl:QuickDrawOverride (r ovr mat)
  (Remote>>Agl:ListSubst (Agl:QuickDrawFrom r (if (and ovr mat) mat *qd:matnew*)) 5 (if ovr "1" "0"))
)

;;;  A row of the presets file with its 55 columns (the band, assembly, ends, corners, Custom
;;;  band settings, hatch and view columns of an older file: empty, given their defaults by
;;;  Agl:QuickDrawFix; ends and corners on when they are not the defaults, see
;;;  Remote>>Agl:MaterialFix):
(defun Agl:QuickDrawPad (row)
  (while (< (length row) 55) (setq row (append row (list ""))))
  row
)

;;;  Values of a row of the presets file: the behaviors checked as those of a material (see
;;;  Remote>>Agl:MaterialFix). A preset of an older file drawn with the behaviors of its
;;;  material (Override "0", or no Override column: written before the presets had
;;;  behaviors) gets those of its material (the material as edited), and keeps a method of
;;;  its own when it had one; Override is then "1". A preset of a file without the border
;;;  columns (no outline key) gets the border of its material. Its group as in the groups
;;;  (any case; a group not listed there is kept, as in the Materials window). Its view Cut or
;;;  Surface (an older file: Surface in the Elevation group), its material and view after
;;;  *mt:moved* (the Modular Brick of DynALisp 1.1: Brick, Surface):
(defun Agl:QuickDrawFix (row / m)
  (setq row (Agl:QuickDrawPad row))
  (setq row (Remote>>Agl:ListSubst row *qd:view* (Remote>>Agl:MaterialView (nth *qd:view* row) (nth 1 row)))
        m   (Remote>>Agl:MaterialMoved (nth 3 row) (nth *qd:view* row))
        row (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst row 3 (car m)) *qd:view* (cadr m))
  )
  ;;  One gap (13), in drawing units: the metric gap (15) of an older file is its gap when it
  ;;  has none, then no longer used:
  (if (= "" (vl-string-trim " " (nth 13 row))) (setq row (Remote>>Agl:ListSubst row 13 (nth 15 row))))
  (setq row (Remote>>Agl:ListSubst row 15 ""))
  (setq row (Remote>>Agl:ListSubst row 1 (Remote>>Agl:GroupCase (nth 1 row))))
  (setq row (Remote>>Agl:ListSubst row
                                   4
                                   (cond ((car (vl-some '(lambda (x) (if (= (strcase (nth 4 row)) (strcase (car x))) x)) *qd:modes*)))
                                         ("")
                                   )
            )
  )
  (if (/= "1" (nth 5 row))
    (progn
      (setq m   (if (/= "0" (nth 5 row)) (nth 4 row) "")
            row (Agl:QuickDrawOverride row T (Remote>>Agl:MaterialGet (nth 3 row)))
      )
      (if (/= "" m) (setq row (Remote>>Agl:ListSubst row 4 m)))
    )
  )
  (if (= "" (nth *qd:border* row))
    (setq row (Remote>>Agl:MaterialBorderOf row
                                            (cond ((Remote>>Agl:MaterialGet (nth 3 row))) (*qd:matnew*))
                                            *qd:border*
                                            *qd:noborder*
              )
    )
  )
  (setq row (Agl:QuickDrawFrom row (Remote>>Agl:MaterialFix (Agl:QuickDrawMatRaw *qd:matnew* row))))
  (Agl:QuickDrawHatchFix (Agl:QuickDrawBandFix row))
)

;;;  The hatch of the preset row (see *qd:hatch*): a preset of an older file, without it, gets a
;;;  hatch with the key and the properties of its material; the key in upper case, No hatch
;;;  "1" or "0":
(defun Agl:QuickDrawHatchFix (row / i)
  (if (not (member (nth *qd:nohatch* row) '("0" "1")))
    (progn
      (setq i (1- *qd:hatch*))
      (foreach v *qd:hatchnew* (setq row (Remote>>Agl:ListSubst row (setq i (1+ i)) v)))
    )
  )
  (Remote>>Agl:ListSubst row *qd:hatch* (strcase (vl-string-trim " " (nth *qd:hatch* row))))
)

;;;  Custom band settings of the preset row ("1" or "0"), ends-on and corners-on (39, 40) the
;;;  same. A preset of an older file, without it, gets it on when its band was not drawn as the
;;;  defaults (its own ends or corners, the hatch from the drawing origin, scaled by the width or from an origin on the line), the ends or corners it
;;;  did not have of its own set to the defaults, so it draws as before:
(defun Agl:QuickDrawBandFix (row / on)
  (if (member (nth *qd:bandon* row) '("0" "1"))
    (setq on (= "1" (nth *qd:bandon* row)))
    (progn
      (setq on (or (= "1" (nth 39 row))
                   (= "1" (nth 40 row))
                   (= "Origin" (nth 36 row))
                   (= "1" (nth 9 row))
                   (= "1" (nth 11 row))
               )
      )
      (if (and on (/= "1" (nth 39 row)))
        (setq row (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst row 29 "Square") 30 "") 31 "45"))
      )
      (if (and on (/= "1" (nth 40 row)))
        (setq row (Remote>>Agl:ListSubst
                    (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst row 32 "Mitered") 33 "4") 34 "First")
                    35
                    "Interrupted"
                  )
        )
      )
    )
  )
  (setq on (if on "1" "0"))
  (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst row *qd:bandon* on) 39 on) 40 on)
)

;;;  A default preset (id group name material): the behaviors and border of its default material
;;;  (its hatch preset in Res\HatchPresets.csv as shipped, see Remote>>Agl:MaterialDefs):
(defun Agl:QuickDrawDefault (row)
  (Agl:QuickDrawFix (Agl:QuickDrawOverride (Agl:QuickDrawPad row) T (assoc (nth 3 row) (Remote>>Agl:MaterialDefs))))
)

;;  Default presets, restored by the Reset Selected and Reset All buttons: those of
;;  *qd:defrows* given the behaviors and the border of their default material (see
;;  Agl:QuickDrawDefault; the same list as DefRows in Installer\Core\Data\QuickDrawTab.cs):
(setq *qd:defrows*
  '(("qd-Demolition" "Phase" "Demolition" "mt-Demolition" "")
    ("qd-NotInContract" "Phase" "Not In Contract" "mt-NotInContract" "")
    ("qd-Existing" "Phase" "Existing" "mt-Existing" "")
    ("qd-Concrete" "Section" "Concrete" "mt-Concrete" "")
    ("qd-LightweightConcrete" "Section" "Lightweight Concrete" "mt-LightweightConcrete" "")
    ("qd-Mortar" "Section" "Mortar" "mt-Mortar" "")
    ("qd-Brick" "Section" "Brick" "mt-Brick" "")
    ("qd-Stone" "Section" "Stone" "mt-Stone" "")
    ("qd-CMU" "Section" "CMU" "mt-CMU" "")
    ("qd-Firebrick" "Section" "Firebrick" "mt-Firebrick" "")
    ("qd-Marble" "Section" "Marble" "mt-Marble" "")
    ("qd-Grout" "Section" "Grout" "mt-Grout" "")
    ("qd-Iron" "Section" "Iron" "mt-Iron" "")
    ("qd-Steel" "Section" "Steel" "mt-Steel" "")
    ("qd-Bronze" "Section" "Bronze" "mt-Bronze" "")
    ("qd-Lead" "Section" "Lead" "mt-Lead" "")
    ("qd-Aluminium" "Section" "Aluminium" "mt-Aluminium" "")
    ("qd-Plywood" "Section" "Plywood" "mt-Plywood" "")
    ("qd-WoodPlank" "Section" "Wood Plank" "mt-WoodPlank" "")
    ("qd-WoodFrame" "Section" "Wood Frame" "mt-WoodFrame" "")
    ("qd-Particleboard" "Section" "Particleboard" "mt-Particleboard" "")
    ("qd-Hardboard" "Section" "Hardboard" "mt-Hardboard" "")
    ("qd-Plastic" "Section" "Plastic" "mt-Plastic" "")
    ("qd-LooseInsulation" "Section" "Loose Insulation" "mt-LooseInsulation" "")
    ("qd-SprayInsulation" "Section" "Spray Insulation" "mt-SprayInsulation" "")
    ("qd-RigidInsulation" "Section" "Rigid Insulation" "mt-RigidInsulation" "")
    ("qd-Gypsum" "Section" "Gypsum" "mt-Gypsum" "")
    ("qd-Plaster" "Section" "Plaster" "mt-Plaster" "")
    ("qd-CompactedSoil" "Section" "Compacted Soil" "mt-CompactedSoil" "")
    ("qd-Topsoil" "Section" "Topsoil" "mt-Topsoil" "")
    ("qd-UndisturbedSoil" "Section" "Undisturbed Soil" "mt-UndisturbedSoil" "")
    ("qd-Sand" "Section" "Sand" "mt-Sand" "")
    ("qd-Asphalt" "Section" "Asphalt" "mt-Asphalt" "")
    ("qd-Gravel" "Section" "Gravel" "mt-Gravel" "")
    ("qd-CrushedStone" "Section" "Crushed Stone" "mt-CrushedStone" "")
   )
)
(setq *qd:defaults* (mapcar 'Agl:QuickDrawDefault *qd:defrows*))

;;;  Read the presets file. Default presets missing from the file are added with their default values:
(defun Agl:QuickDrawRead ()
  (Remote>>Agl:PresetRead "QuickDraw" *qd:defaults* 'Agl:QuickDrawFix)
)

;;;  Return the preset id, with the values edited by the user:
(defun Agl:QuickDrawGet (id)
  (Remote>>Agl:PresetGet "QuickDraw" *qd:defaults* 'Agl:QuickDrawFix id)
)

;;-------------------------=={ Dialog }==------------------------;;

;;  The Quick Draw window (Res\Agl-QuickDraw.xaml, a tab of the Manager) is shown by
;;  AggioCad.Windows.dll, its presets made into rows, read back, checked and saved with the
;;  aliases by AggioCad.Core.dll with no Lisp in between (Agl:QuickDrawWindow, see
;;  Agl:QuickDrawDialog; Installer\Core\Data\QuickDrawTab.cs). The Lisp of the window it
;;  replaced (Dyl:QuickDrawDlg, the App part of the preset engine, and the functions it ran)
;;  was removed once the witness files confirmed the plugin gives the same values (section
;;  qdtab, 2026-12-08); git keeps its code. What stays here: the windows opened from it (see
;;  Agl:QuickDrawTabCode) and what is shown of the assemblies when the plugin cannot make it
;;  (Agl:QuickDrawTabAsms).

;;;  Material of the preset r, joined to the hatch preset of its view (see
;;;  Remote>>Agl:MaterialGetAs), the defaults when it no longer exists:
(defun Agl:QuickDrawDlgMat (r)
  (cond ((Remote>>Agl:MaterialGetAs (nth 3 r) (Remote>>Agl:MaterialView (nth *qd:view* r) (nth 1 r))))
        (*qd:matnew*)
  )
)

;;;  A name as it is sorted: in upper case, its numbers padded with zeros, so W2a comes before
;;;  W10a (the numbers of the assemblies of the building code):
(defun Agl:QuickDrawNatKey (str / out num)
  (setq out ""
        num ""
  )
  (foreach c (vl-string->list (strcase str))
    (if (< 47 c 58)
      (setq num (strcat num (chr c)))
      (setq out (strcat out (Agl:QuickDrawNatPad num) (chr c))
            num ""
      )
    )
  )
  (strcat out (Agl:QuickDrawNatPad num))
)

;;; Return the number n (a text) padded with zeros to 8 digits, so it sorts as a number.
(defun Agl:QuickDrawNatPad (n)
  (if (= "" n) "" (strcat (substr "00000000" 1 (max 0 (- 8 (strlen n)))) n))
)

;;;  T when the preset r is drawn as an assembly (Linear, Offset, or a method asked when drawn):
(defun Agl:QuickDrawDlgAssembly-p (r)
  (and (member (nth 4 r) '("Linear" "Offset" "")) (= "1" (nth 37 r)))
)

;;;  The description of the assembly of the layers ls (see Remote>>Agl:MaterialLayers) under
;;;  its preview: its total thickness, then each layer on a line of its own, from its left
;;;  border, with its thickness (the load-bearing layers marked, and what else they are), in the
;;;  units of the drawing, then its thermal resistance and its mass per area (from the data of
;;;  its materials, qd:mrows: the material rows read by the window, see
;;;  Remote>>Agl:MaterialAssemblyData); "" without layers:
(defun Agl:QuickDrawLayersDesc (ls ext / rec)
  (if ls
    (apply 'strcat
           (cons (strcat "Total thickness  "
                         (rtos (apply '+ (cons 0.0 (mapcar '(lambda (l) (cond ((distof (caddr l) 2)) (0.0))) ls))))
                 )
                 (append
                   (mapcar '(lambda (l)
                              (strcat "\n"
                                      (progn
                                        (setq rec (Agl:QuickDrawGalleryMat (cadr l)))
                                        (strcat (if rec (nth 2 rec) (cadr l))
                                                (if (nth 8 l)
                                                  (strcat " + "
                                                          (if (setq rec (Agl:QuickDrawGalleryMat (car (nth 8 l)))) (nth 2 rec) (car (nth 8 l)))
                                                          " " (cadr (nth 8 l)) "%"
                                                  )
                                                  ""
                                                )
                                                "  " (rtos (distof (caddr l) 2))
                                                (if (= "1" (nth 6 l)) "  (load-bearing)" "")
                                                (if (= "1" (nth 9 l)) "  (variable)" "")
                                                (if (= "1" (nth 10 l)) "  (low permeance)" "")
                                        )
                                      )
                              )
                            )
                           ls
                   )
                   (list "\n\n" (Remote>>Agl:MaterialAssemblyText (Remote>>Agl:MaterialAssemblyData ls qd:mrows ext)))
                 )
           )
    )
    ""
  )
)

;;;  The assembly presets (Agl:QuickDrawAsmRead) sorted by group and name (Agl:QuickDrawNatKey),
;;;  kept with the read they were sorted from and the place of each one in it (*qd:asmsorted*:
;;;  (read sorted places), see Agl:QuickDrawAsmShowsCore): sorted again
;;;  only once they were read again. Each name made into its key once, not at each comparison:
;;;  the 860 assemblies of the building code, sorted at each Quick Draw window, took seconds:
(defun Agl:QuickDrawAsmSorted (/ all idx)
  (setq all (Agl:QuickDrawAsmRead))
  (if (not (and *qd:asmsorted* (eq all (car *qd:asmsorted*))))
    (setq idx            (vl-sort-i (mapcar '(lambda (a) (Agl:QuickDrawNatKey (strcat (nth 1 a) "\t" (nth 2 a)))) all) '<)
          *qd:asmsorted* (list all (mapcar '(lambda (i) (nth i all)) idx) idx)
    )
  )
  (cadr *qd:asmsorted*)
)

;;;  What the Quick Draw window shows of each assembly preset of the list asms
;;;  (Agl:QuickDrawAsmSorted), as pst/follow/rows: ((id what-it-shows...) ...) (see
;;;  Agl:QuickDrawAsmShow). Kept (*qd:asmshows*: (asms context rows)) and made again only for
;;;  another list, or when what they are made from changed: the materials and their data (the
;;;  hatch of each layer, the description), the drawing scale and units (the previews, the
;;;  thicknesses). Made at each Quick Draw window, the 860 assemblies took seconds. Kept for
;;;  the whole session too (*qd:asmshowsbb*, Remote>>Agl:SessionKept, with the scale and units
;;;  of the drawing): made in each new drawing, they took 1.2 s:
(defun Agl:QuickDrawAsmShows (asms / ctx)
  (setq ctx (list pst:mats qd:mrows
                  (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN" "UNITMODE"))
            )
  )
  (if (not (and *qd:asmshows* (eq asms (car *qd:asmshows*)) (equal ctx (cadr *qd:asmshows*))))
    (setq *qd:asmshows*
           (list asms
                 ctx
                 (cond
                   ((Remote>>Agl:ManagerTimed "Quick Draw: assemblies shown by the Core" 'Agl:QuickDrawAsmShowsCore (list asms)))
                   ((Remote>>Agl:SessionKept '*qd:asmshowsbb*
                                             (list (caddr ctx) (length asms))
                                             'mapcar
                                             (list '(lambda (a) (cons (car a) (Agl:QuickDrawAsmShow a))) asms)
                    )
                   )
                 )
           )
    )
  )
  (caddr *qd:asmshows*)
)

;;;  The same made by AggioCad.Core when it is loaded (Installer\Core\Data\Shows.cs, kept by it
;;;  for the session), for the assemblies sorted from those it read (*qd:asmsorted*): its rows,
;;;  in the order the assemblies were read, put in the order of asms, the units of each pattern
;;;  given by the Lisp (Remote>>Agl:MaterialPatUnits, found on the support path of AutoCAD); nil
;;;  when the Lisp makes them (the plugin not loaded, units that are not decimal, an assembly or
;;;  a material the Lisp reads, an assembly of another list):
(defun Agl:QuickDrawAsmShowsCore (asms / vars pats rows res)
  (if (and Agl:AsmShows
           Agl:AsmPats
           (eq asms (cadr *qd:asmsorted*))
           (setq vars (cons *agl:contents (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN")))
                 pats (apply 'Agl:AsmPats vars)
           )
           (setq rows (apply 'Agl:AsmShows
                             (append vars
                                     (apply 'append
                                            (mapcar '(lambda (p / u)
                                                       (setq u (Remote>>Agl:MaterialPatUnits p))
                                                       (list p (cond ((car u)) ("")) (cond ((cdr u)) ("")))
                                                     )
                                                    pats
                                            )
                                     )
                             )
                      )
           )
           (= (length rows) (length asms))
      )
    (progn
      (setq res (mapcar '(lambda (i) (nth i rows)) (caddr *qd:asmsorted*)))
      ;;  (each row the one of its assembly, else made by the Lisp:)
      (if (vl-every '(lambda (a r) (= (car a) (car r))) asms res) res)
    )
  )
)

;;  Both made again when DynALisp loads:
(setq *qd:asmsorted* nil
      *qd:asmshows*  nil
)

;;;  Show the Quick Draw window (Res\Agl-QuickDraw.xaml, a tab of the Manager). Shown by
;;;  AggioCad.Windows.dll, its presets made into rows, read back, checked and saved with the
;;;  aliases by AggioCad.Core.dll with no Lisp in between (Agl:QuickDrawWindow:
;;;  Installer\Windows\PresetTabs.cs, Installer\Core\Data\QuickDrawTab.cs, the same values as
;;;  the preset engine gave, checked by the witness files, section qdtab). The Lisp gives it
;;;  what only the Lisp has (Agl:QuickDrawTabCtx): the layer keys, then, asked once when the
;;;  window opens (status -3, so a click of the Manager is answered at once), the units of the
;;;  patterns of the previews and the names an alias cannot take (Agl:QuickDrawTabOnce); what
;;;  is shown of the assemblies when the C# cannot make it (status -1: a drawing whose lengths
;;;  are not decimal, the assemblies read by the Lisp; Agl:QuickDrawTabAsms, given again after
;;;  the Assembly Presets window); it tells which new aliases are commands of AutoCAD (status
;;;  -4: getcname, their names given) and runs the buttons that need it (Agl:QuickDrawTabCode),
;;;  the window then shown again on the presets being edited. The assemblies of an older file
;;;  are migrated first (Agl:QuickDrawAsmMigrate, only when a preset still has its layers), a
;;;  materials file of DynALisp 1.1 split (the Core reads the files written). Draw and Save
;;;  write the presets file and the aliases; returns the preset to draw on Draw (its row), nil
;;;  on Save and Cancel:
(defun Agl:QuickDrawDialog (/ file path tabs more res sta add once lasm asms)
  (setq file "Agl-QuickDraw.xaml"
        path (Agl:WinFile file)
        tabs (Agl:WinTab-p file)
        more T
  )
  (Remote>>Agl:MaterialMigrate)
  (if (vl-some '(lambda (r) (vl-string-search ":" (cond ((nth *qd:layerscol* r)) (""))))
               (Remote>>Agl:PresetCsv "QuickDraw")
      )
    (Remote>>Agl:ManagerTimed "Quick Draw: assemblies migrated" 'Agl:QuickDrawAsmMigrate nil)
  )
  (cond
    ((not (and Agl:QuickDrawWindow Agl:PresetTabPats Agl:AsmPats))
     (princ "\n--> Quick Draw needs AggioCad.Windows.dll and AggioCad.Core.dll (not blocked by SECURELOAD).")
     nil
    )
    ((not path) (princ (strcat "\n--> Window file not found: " file)) nil)
    (T
     (if tabs (setq *agl:wintab* nil))
     (while more
       (setq res  (Remote>>Agl:ManagerTimed "Window shown (Core)"
                                            'Agl:QuickDrawWindow
                                            (list path
                                                  (Agl:QuickDrawTabCtx path tabs (append (if add add once) (if lasm (list (cons "asms" asms)))))
                                            )
                  )
             sta  (car res)
             more nil
             add  nil
       )
       (cond
         ((= -3 sta) (setq once (Agl:QuickDrawTabOnce) more T))
         ;;  (asked once: none, the window shows no assembly)
         ((and (= -1 sta) (not lasm))
          (setq asms (Remote>>Agl:ManagerTimed "Quick Draw: assemblies shown by the Lisp" 'Agl:QuickDrawTabAsms nil)
                lasm T
                more T
          )
         )
         ((= -4 sta)
          (setq add  (list '("resume" . T) (cons "cmdnames" (vl-remove-if-not 'getcname (cdr (assoc "names" (cdr res))))))
                more T
          )
         )
         ((and sta (<= 3 sta) (/= *agl:wintabcode* sta))
          (setq add  (cons '("resume" . T) (Agl:QuickDrawTabCode sta res))
                more T
          )
          ;;  (the assemblies shown by the Lisp made again: they may have been edited in the
          ;;  Assembly Presets window)
          (if (and lasm (= *mt:layerspick* sta)) (setq asms (Agl:QuickDrawTabAsms)))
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
     (if (= 1 sta) (cdr (assoc "shown" (cdr res))))
    )
  )
)

;;;  What the Quick Draw window gets from the Lisp at each call (see
;;;  Installer\Windows\PresetTabs.cs), on the window file path, with the tabs of the Manager
;;;  (tabs T), and more (what Agl:QuickDrawTabOnce gives, what a button gives the window shown
;;;  again, the assemblies shown by the Lisp): the system variables, the default Show group, the
;;;  layer keys, the tabs and the Open Docs buttons:
(defun Agl:QuickDrawTabCtx (path tabs more)
  (append
    (list (cons "contents" *agl:contents)
          (cons "vars" (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN")))
          (cons "shw" (cond ((getenv "DynalispPresetShowQuickDraw")) ("")))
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
;;;  materials (the previews of the Material list) and of the assemblies (Agl:AsmPats, their
;;;  previews), see Remote>>Agl:MaterialTabUnits, and the names an alias cannot take
;;;  (Remote>>Agl:PresetCmdsTaken):
(defun Agl:QuickDrawTabOnce (/ pats)
  (foreach p (append (Agl:PresetTabPats *agl:contents (getvar "DIMZIN") "QuickDraw")
                     (apply 'Agl:AsmPats
                            (cons *agl:contents (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN")))
                     )
             )
    (if (not (member p pats)) (setq pats (cons p pats)))
  )
  (list (cons "pats" (mapcar 'Remote>>Agl:MaterialTabUnits (reverse pats)))
        (cons "taken" (Remote>>Agl:PresetCmdsTaken))
  )
)

;;;  The assemblies of the window when the C# cannot show them (status -1): sorted by group and
;;;  name (Agl:QuickDrawAsmSorted), each one (id name bearing layers width preview description),
;;;  bearing "1" when a layer of it is load-bearing, what is shown of it made by the Lisp
;;;  (Agl:QuickDrawAsmShows, on the materials read as the window reads them):
(defun Agl:QuickDrawTabAsms (/ pst:mats qd:mrows asms)
  (setq pst:mats (Remote>>Agl:MaterialRead)
        qd:mrows (cadr (Remote>>Agl:MaterialBoth))
        asms     (Agl:QuickDrawAsmSorted)
  )
  (mapcar '(lambda (a s)
             (append (list (car a)
                           (nth 2 a)
                           (if (vl-some '(lambda (l) (= "1" (nth 6 l))) (Remote>>Agl:MaterialLayers (nth 3 a))) "1" "0")
                     )
                     (cdr s)
             )
           )
          asms
          (Agl:QuickDrawAsmShows asms)
  )
)

;;;  The codes of the buttons that need the Lisp (sta, the window answer res: its preset shown
;;;  r), run here; what the window shown again is given ((key . value) ...: the groups renamed,
;;;  the values given to the presets selected): 8 the Preset Groups window; 9 the Materials
;;;  window on the material of r, the material selected on OK given to column 3;
;;;  *mt:layerspick* the Assembly Presets window on the assembly of r, the one selected on OK
;;;  given to its column; *mt:bandpick* the Band Settings window, *mt:borderpick* the Border
;;;  Settings window, *mt:hatchsetpick* the Hatch Settings window, their values given on OK:
(defun Agl:QuickDrawTabCode (sta res / r ren v mt:keys)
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
    ((= *mt:layerspick* sta)
     (if (setq v (Agl:QuickDrawAsmDialog nil r)) (list (cons "put" (list (cons *qd:layerscol* (car v))))))
    )
    ((= *mt:bandpick* sta)
     (if (setq v (Agl:QuickDrawBandDialog r))
       (list (cons "put" (mapcar '(lambda (p) (cons (cdr (assoc (car p) *qd:behaviors*)) (cdr p))) v)))
     )
    )
    ((member sta (list *mt:borderpick* *mt:hatchsetpick*))
     ;;  (the layer keys of their list: those of the materials, of the borders of the defaults
     ;;  and of the preset, see Remote>>Agl:MaterialDlgKeys)
     (Remote>>Agl:MaterialDlgKeys nil (mapcar '(lambda (x) (nth *qd:border* x)) (cons r *qd:defaults*)))
     (if (setq v (if (= *mt:borderpick* sta) (Agl:QuickDrawBorderDialog r) (Agl:QuickDrawHatchDialog r)))
       (list (cons "put" v))
     )
    )
  )
)

;;-------------------------=={ Band Settings window }==------------------------;;

;;  The open button of Custom band settings (Behaviors box) opens the Band Settings window
;;  (Res\Agl-QuickDrawBandSettings.xaml, shown by AggioCad.Windows.dll) on the preset shown:
;;  the tiles of *mt:bandwindows*, their values those of the material of the preset with its
;;  behaviors as stored (Agl:QuickDrawMatRaw; the button is greyed out while Custom band
;;  settings is off). The window greys out the values what is picked does not use, checks the
;;  numbers and sketches the ends and the corners; OK gives them to every preset selected (see
;;  Agl:QuickDrawTabCode).

;;;  The values of the window for the tiles of a band window, the material m: a popup its
;;;  labels, the keys of its items and the index of the one picked, an edit box its text:
(defun Agl:QuickDrawBandVals (tiles m / v res)
  (foreach x tiles
    (setq v   (cond ((nth (cdr (assoc (car x) *mt:behaviortiles*)) m)) (""))
          res (append res
                      (if (= 'edit (caddr x))
                        (list (cons (car x) v))
                        (list (cons (strcat (car x) "/list") (mapcar 'cadr (caddr x)))
                              (cons (strcat (car x) "/vals") (mapcar 'car (caddr x)))
                              (cons (car x) (itoa (cond ((vl-position v (mapcar 'car (caddr x)))) (0))))
                        )
                      )
              )
    )
  )
  res
)

;;;  The Band Settings window on the preset r. Returns its values ((key . value) ...) on OK,
;;;  nil on Cancel (or when the window cannot be shown). The method of the preset (mth, no
;;;  control), its justification (mjs, no control: the line of the sketches) and solid ("1": a SOLID hatch, without scale or
;;;  origin) are given with them. Pick... closes it with *mt:originpick*: the hatch origin is
;;;  picked on a sample band of the material with the values of the window (see
;;;  Remote>>Agl:MaterialOriginPick), and the window opens again on it. The values are checked
;;;  again (see Remote>>Agl:MaterialDlgCheck; the factor and the offsets only while their
;;;  checkbox is on): one not valid is said, nothing given:
(defun Agl:QuickDrawBandDialog (r / tiles m res vals msg p)
  (setq tiles (cddr (assoc "BandSettings" *mt:bandwindows*))
        m     (Agl:QuickDrawMatRaw (Agl:QuickDrawDlgMat r) r)
  )
  (while
    (progn
      (setq res  (Agl:WinShow "Agl-QuickDrawBandSettings.xaml"
                              (append (list (cons "mth" (cond ((nth 4 r)) ("")))
                                            ;;  (for the sketches: the line drawn)
                                            (cons "mjs" (cond ((nth (cdr (assoc "mjs" *qd:behaviors*)) r)) ("")))
                                            (Agl:WinTog "solid" (= "SOLID" (strcase (cond ((nth 3 m)) ("")))))
                                      )
                                      (Agl:QuickDrawBandVals tiles m)
                              )
                 )
            vals (if (member (car res) (list 1 *mt:originpick*))
                   (mapcar '(lambda (x)
                              (cons (car x)
                                    (if (= 'edit (caddr x))
                                      (vl-string-trim " " (cond ((Agl:WinGet res (car x))) ("")))
                                      (car (nth (Agl:WinIdx res (car x)) (caddr x)))
                                    )
                              )
                            )
                           tiles
                   )
                 )
      )
      (= *mt:originpick* (car res))
    )
    ;;  Pick...: the values of the window in the material, then the origin picked:
    (foreach v vals (setq m (Remote>>Agl:ListSubst m (cdr (assoc (car v) *mt:behaviortiles*)) (cdr v))))
    (if (setq p (Remote>>Agl:MaterialOriginPick m))
      (foreach v p (setq m (Remote>>Agl:ListSubst m (cdr (assoc (car v) *mt:behaviortiles*)) (cdr v))))
    )
  )
  (if (= 1 (car res))
    (progn
      (foreach v vals
        (if (and (not msg)
                 (not (and (= "mfc" (car v)) (/= "1" (cdr (assoc "msw" vals)))))
                 (not (and (member (car v) '("moa" "mof")) (/= "1" (cdr (assoc "mor" vals)))))
            )
          (setq msg (Remote>>Agl:MaterialDlgCheck (car v) (cdr v)))
        )
      )
      (if msg (progn (alert msg) nil) vals)
    )
  )
)

;;-------------------------=={ Border Settings window }==------------------------;;

;;  The open button of Has a border (Parameters box) opens the Border Settings window
;;  (Res\Agl-QuickDrawBorderSettings.xaml) on the border of the preset shown: its layer key
;;  and the properties of the key it overrides, the border columns of the preset (from
;;  *qd:border*, in the order of *mt:bordertiles*). The open button of Has a hatch opens the
;;  Hatch Settings window (Res\Agl-QuickDrawHatchSettings.xaml) the same way on the hatch of
;;  the preset (from *qd:hatch*, in the order of *mt:hatchtiles*: its layer key, "" for the
;;  hatch layer key of its material, From material in the window). The open buttons of
;;  those windows close them (the layer key: the Layer Keys window, *mt:borderkeypick*; the
;;  color: the color window of AutoCAD, *mt:colorpick*), and they open again on what was
;;  picked. OK gives the values to every preset selected (see Agl:QuickDrawTabCode). The same
;;  windows edit the border and the hatch of a Hatch layer of an assembly, opened by the
;;  Assembly Presets window itself (sub "1").

;;;  The tiles of the Hatch Settings window with the column of their value in a preset:
(defun Agl:QuickDrawHatchTiles (/ i)
  (setq i (1- *qd:hatch*))
  (mapcar '(lambda (x) (cons (car x) (setq i (1+ i)))) *mt:hatchtiles*)
)

;;;  The values of a window of tiles (the border tiles, the hatch tiles) for the columns of the
;;;  preset r, the layer keys keys ("": From material) and the layer keys defined lks:
(defun Agl:QuickDrawPropsVals (r tiles keys lks / res)
  (foreach x tiles
    (setq res (append res
                      (cond
                        ((member (car x) '("out" "hky"))
                         (list (cons (strcat (car x) "/list")
                                     (mapcar '(lambda (k)
                                                (cond ((= "" k) "From material") ((assoc k lks) k) ((strcat k "   (not defined)")))
                                              )
                                             keys
                                     )
                               )
                               (cons (strcat (car x) "/vals") keys)
                               (cons (car x) (itoa (cond ((vl-position (nth (cdr x) r) keys)) (0))))
                         )
                        )
                        ((= "bwt" (car x))
                         (list (cons "bwt/list" (mapcar '(lambda (w) (strcat (rtos (/ (atoi w) 100.0) 2 2) " mm")) *mt:weights*))
                               (cons "bwt/vals" *mt:weights*)
                               (cons "bwt" (itoa (cond ((vl-position (nth (cdr x) r) *mt:weights*)) (0))))
                         )
                        )
                        ((list (cons (car x) (cond ((nth (cdr x) r)) (""))))))
              )
    )
  )
  res
)

;;;  The window file of tiles (their first one the layer key) on the preset r. Returns its
;;;  values ((column . value) ...) on OK, nil on Cancel (or when the window cannot be shown).
;;;  An override on is checked again (see Remote>>Agl:MaterialDlgCheck): one not valid is said,
;;;  nothing given. The layer key of a hatch may be "" (From material), not that of a
;;;  border:
(defun Agl:QuickDrawPropsDialog (r file tiles / hatch col lks keys res k v msg)
  (setq hatch (= "hky" (caar tiles))
        col   (cdar tiles)
        lks   (Remote>>Agl:LayerKeyRead)
        keys  (if hatch (cons "" mt:keys) mt:keys)
  )
  (while
    (progn
      (if (and (/= "" (nth col r)) (not (member (nth col r) keys)))
        (setq keys (append keys (list (nth col r))))
      )
      (setq res (Agl:WinShow file (cons (cons "sub" "0") (Agl:QuickDrawPropsVals r tiles keys lks))))
      (if (member (car res) (list 1 *mt:borderkeypick* *mt:colorpick*))
        (foreach x tiles
          (setq v (cond ((= col (cdr x)) (cond ((nth (Agl:WinIdx res (car x)) keys)) ("")))
                        ((= "bwt" (car x)) (nth (Agl:WinIdx res "bwt") *mt:weights*))
                        ((vl-string-trim " " (cond ((Agl:WinGet res (car x))) (""))))
                  )
                r (Remote>>Agl:ListSubst r (cdr x) (if (= "blt" (car x)) (strcase v) v))
          )
        )
      )
      (member (car res) (list *mt:borderkeypick* *mt:colorpick*))
    )
    (cond
      ((= *mt:borderkeypick* (car res))
       (if (setq k (Remote>>Agl:LayerKeyPick (nth col r))) (setq r (Remote>>Agl:ListSubst r col k)))
      )
      ((setq v (Remote>>Agl:MaterialColorPick (nth (cdr (assoc "bcv" tiles)) r)))
       (setq r (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst r (cdr (assoc "bcv" tiles)) v) (cdr (assoc "bco" tiles)) "1"))
      )
    )
  )
  (if (= 1 (car res))
    (progn
      (foreach x '(("bco" . "bcv") ("blo" . "blt") ("bso" . "bsc") ("bto" . "btr"))
        (if (and (not msg) (= "1" (nth (cdr (assoc (car x) tiles)) r)))
          (setq msg (Remote>>Agl:MaterialDlgCheck (cdr x) (nth (cdr (assoc (cdr x) tiles)) r)))
        )
      )
      (cond
        (msg (alert msg) nil)
        ((and (not hatch) (= "" (nth col r))) (alert "No layer key for the border: add one in the Layer Keys window.") nil)
        ((mapcar '(lambda (x) (cons (cdr x) (nth (cdr x) r))) tiles))
      )
    )
  )
)

;;;  The Border Settings window on the preset r (see Agl:QuickDrawPropsDialog):
(defun Agl:QuickDrawBorderDialog (r)
  (Agl:QuickDrawPropsDialog r "Agl-QuickDrawBorderSettings.xaml" (Remote>>Agl:MaterialBorderTiles *qd:border*))
)

;;;  The Hatch Settings window on the preset r (see Agl:QuickDrawPropsDialog):
(defun Agl:QuickDrawHatchDialog (r)
  (Agl:QuickDrawPropsDialog r "Agl-QuickDrawHatchSettings.xaml" (Agl:QuickDrawHatchTiles))
)

;;-------------------------=={ Assembly Presets window }==------------------------;;

;;  The Assembly Presets window (Res\Agl-AssemblyPresets.xaml) is shown, read back, checked
;;  and saved by AggioCad.Windows.dll and AggioCad.Core.dll (Agl:AsmWindow,
;;  Installer\Windows\PresetTabs.cs and Installer\Core\Data\AsmTab.cs), opened by the open
;;  button of Assembly in the Quick Draw window on the assembly of the preset shown, or by its
;;  tab of the Manager (see Agl:QuickDrawAsmDialog). Its presets are the assemblies (id group
;;  name layers, file Res\QuickDrawAssemblies.csv, spec "QuickDrawAssembly" of
;;  Remote\Agl-QuickDrawPresets.lsp), read below as Quick Draw draws them. Its Lisp window code
;;  (the spec of the preset engine) is gone; what it gave is kept by the witness files
;;  (Installer\Core\Tests\Witness\Kept, sections asmwin and asmtab).

;;;  The assembly presets as saved, with the default assemblies missing from the file (see
;;;  Agl:QuickDrawAsmDefs), their thicknesses in the units of the drawing (see
;;;  Agl:QuickDrawAsmToDwg); read again once their file changed or in a drawing of other units.
;;;  And the one of id:
(defun Agl:QuickDrawAsmRead (/ f s)
  (setq f (Remote>>Agl:PresetFile "QuickDrawAssembly")
        s (list f (vl-file-systime f) (Agl:QuickDrawAsmFactor))
  )
  ;;  Kept for the whole session too (*qd:asmreadbb*, Remote>>Agl:SessionKept, with the
  ;;  units of the drawing): read and fixed in each new drawing, the 860 assemblies took 1.3 s
  ;;  of the first Quick Draw window (and the materials read them):
  (if (not (and *qd:asmcache* (equal s (car *qd:asmcache*))))
    (setq *qd:asmcache* (cons s
                              (Remote>>Agl:SessionKept '*qd:asmreadbb* (cdr s) 'Agl:QuickDrawAsmReadAll nil)
                        )
    )
  )
  (cdr *qd:asmcache*)
)

;;;  The assemblies read, fixed and in the units of the drawing (see Agl:QuickDrawAsmRead): by
;;;  AggioCad.Core.dll while it is loaded (Agl:AsmRead, Installer\Core\Data\Assemblies.cs, the
;;;  same rows, checked by the witness files: read and fixed in Lisp, the 860 assemblies took
;;;  0.9 s of the first window of each session), else here; also here for a file the core leaves
;;;  to the Lisp (a layer of an older file made of a Quick Draw preset, see
;;;  Agl:QuickDrawAsmFixLayer):
(defun Agl:QuickDrawAsmReadAll ()
  (cond
    ;;  (if, never and: and gives T, not the rows)
    ((if Agl:AsmRead (Agl:AsmRead *agl:contents (Agl:QuickDrawAsmFactor) (getvar "DIMZIN"))))
    ((mapcar 'Agl:QuickDrawAsmToDwg
             (Remote>>Agl:PresetRead "QuickDrawAssembly" (Agl:QuickDrawAsmDefs) 'Agl:QuickDrawAsmFix)
     )
    )
  )
)

;;;  The default assemblies (as-*, Res\QuickDrawAssemblies.csv as shipped, never its user copy):
;;;  the typical assemblies of the building code, read once, as they are written (their
;;;  thicknesses in millimetres, Units "mm"). A user copy has the ones it changed; the others
;;;  are added to it when it is read (see Remote>>Agl:PresetRead), and Reset gives them back.
;;;  Read by AggioCad.Core.dll while it is loaded (Agl:AsmDefs, the same rows):
(defun Agl:QuickDrawAsmDefs ()
  (if (not *qd:asmdefs*)
    (setq *qd:asmdefs*
           (cond
             ((if Agl:AsmDefs (Agl:AsmDefs *agl:contents)))
             ((vl-remove-if-not
                '(lambda (r) (wcmatch (strcase (car r)) (Remote>>Agl:PresetProp "QuickDrawAssembly" 'default)))
                (mapcar 'Agl:QuickDrawAsmFix
                        (Agl:CsvRead (Remote>>Agl:PresetDefault "QuickDrawAssembly")
                                             (length (Remote>>Agl:PresetProp "QuickDrawAssembly" 'header))
                        )
                )
              )
             )
           )
    )
  )
  *qd:asmdefs*
)

;;;  The units of the thicknesses of the assemblies: those of the drawing (Units "", the
;;;  assemblies the user makes), or millimetres (Units "mm", the default assemblies), converted
;;;  to the units of the drawing as they are read, and back as they are saved, so an assembly in
;;;  millimetres draws at its size in every drawing. The drawing units in a millimetre (see
;;;  Remote>>Agl:MaterialUnitMetres: INSUNITS, else MEASUREMENT):
(defun Agl:QuickDrawAsmFactor ()
  (/ 0.001 (Remote>>Agl:MaterialUnitMetres))
)

;;;  The assembly row with its thicknesses multiplied by f (an assembly in millimetres; any
;;;  other as it is), each written with n decimals at most. Layers that are not a valid list
;;;  (tabs in its column 3) are left as they are:
(defun Agl:QuickDrawAsmScale (row f n)
  (if (and (= "mm" (nth 7 row)) (/= 1.0 f) (not (vl-string-search "\t" (nth 3 row))))
    (Remote>>Agl:ListSubst
      row
      3
      (Remote>>Agl:MaterialLayersStr
        (mapcar '(lambda (l)
                   (if (distof (caddr l) 2)
                     (Remote>>Agl:ListSubst l 2 (Remote>>Agl:MaterialNumP (* f (distof (caddr l) 2)) n))
                     l
                   )
                 )
                (Remote>>Agl:MaterialLayers (nth 3 row))
        )
      )
    )
    row
  )
)

;;;  An assembly in millimetres in the units of the drawing (8 decimals, as a value converted
;;;  back gives the millimetres it was; the window gives them back in millimetres, 4 decimals):
(defun Agl:QuickDrawAsmToDwg (row)
  (Agl:QuickDrawAsmScale row (Agl:QuickDrawAsmFactor) 8)
)

;;; Return the assembly id of the assemblies file: its row, found as written, else in any case.
(defun Agl:QuickDrawAsmGet (id / all u)
  (setq all (Agl:QuickDrawAsmRead))
  ;;  (the id as it is written found at once, else in any case:)
  (cond
    ((assoc id all))
    ((setq u (strcase id)) (vl-some '(lambda (a) (if (= u (strcase (car a))) a)) all))
  )
)

;;;  A row of the assemblies file (id group name layers border-lines dividing-lines exterior
;;;  units description load-bearing-rating non-load-bearing-rating stc iic family
;;;  family-description): its units "mm" or
;;;  "" (the units of the drawing), its ratings as they are written (whole numbers checked by
;;;  the window, see AsmTab.RowCheck in Installer\Core\Data\AsmTab.cs),
;;;  its group as in the groups, its exterior side First (its first layer, the default) or
;;;  Last (for the low permeance ratio, see Remote>>Agl:MaterialPermRatio), its layers those that are valid, its lines (see
;;;  Remote>>Agl:MaterialLines) as they are written. A row of an older file: a Hatch layer
;;;  hatched as a Quick Draw preset (its id in place of that of a material) gets the material
;;;  of that preset, and the scale and origin of its hatch when both have their own band
;;;  settings (see Agl:QuickDrawAsmFixLayer); a Space layer becomes a layer of the Void
;;;  material, of its thickness, without a border of its own; a Line layer is no longer a
;;;  layer: when the row has no lines of that kind, the first Line layer on a face (no layer
;;;  with a thickness before it, or none after it) gives its layer key to the Border lines,
;;;  the first one between two layers its key to the Dividing lines. Its family (column 13)
;;;  and the short description of its family (14): in a file written before the families,
;;;  those of the default assembly of its id (as-*, *qd:asmdefs*, read before the file: see
;;;  Agl:QuickDrawAsmRead), else its name alone (a family of one variant):
(defun Agl:QuickDrawAsmFix (row / mats ls bl dl bk dk i new d)
  (while (< (length row) 15) (setq row (append row (list ""))))
  (if (= "" (nth 13 row))
    (progn
      (setq d (if (and *qd:asmdefs* (/= "" (car row)))
                (vl-some '(lambda (a) (if (= (strcase (car row)) (strcase (car a))) a)) *qd:asmdefs*)
              )
            row (Remote>>Agl:ListSubst row 13 (if d (nth 13 d) (nth 2 row)))
      )
      (if (and d (= "" (nth 14 row))) (setq row (Remote>>Agl:ListSubst row 14 (nth 14 d))))
    )
  )
  ;;  Its exterior side: its first layer (an older file), or its last one:
  (setq row (Remote>>Agl:ListSubst row 6 (if (= "LAST" (strcase (nth 6 row))) "Last" "First")))
  ;;  Its units: millimetres, or those of the drawing (an older file):
  (setq row (Remote>>Agl:ListSubst row 7 (if (= "MM" (strcase (nth 7 row))) "mm" "")))
  ;;  (mats: the ids of the materials, read by Agl:QuickDrawAsmFixLayer only for a layer
  ;;  whose id may not be one, see below)
  (setq row  (Remote>>Agl:ListSubst row 1 (Remote>>Agl:GroupCase (nth 1 row)))
        ls   (mapcar 'Agl:QuickDrawAsmFixLayer (Remote>>Agl:MaterialLayers (nth 3 row)))
        bl   (Remote>>Agl:MaterialLines (nth 4 row))
        dl   (Remote>>Agl:MaterialLines (nth 5 row))
        i    0
  )
  (foreach l ls
    (cond
      ((/= "L" (car l))
       (setq new (cons (if (= "S" (car l))
                         (list "P" "mt-Void" (caddr l) "" nil nil nil (cons "1" (Agl:LM:sublst *mt:new* 12 10)))
                         l
                       )
                       new
                 )
       )
      )
      ((and (vl-some '(lambda (x) (/= "L" (car x))) (Agl:LM:sublst ls 0 i))
            (vl-some '(lambda (x) (/= "L" (car x))) (Agl:LM:sublst ls (1+ i) nil))
       )
       (if (and (= "" (nth 5 row)) (not dk)) (setq dk (cadr l)))
      )
      ((and (= "" (nth 4 row)) (not bk)) (setq bk (cadr l)))
    )
    (setq i (1+ i))
  )
  (if bk (setq bl (cons "1" (cons bk (cddr bl)))))
  (if dk (setq dl (cons "1" (cons dk (cddr dl)))))
  (Remote>>Agl:ListSubst
    (Remote>>Agl:ListSubst (Remote>>Agl:ListSubst row 3 (Remote>>Agl:MaterialLayersStr (reverse new))) 4 (Remote>>Agl:MaterialLinesStr bl))
    5
    (Remote>>Agl:MaterialLinesStr dl)
  )
)

;;;  The layer l (see Remote>>Agl:MaterialLayers) of an older file: a Hatch layer whose id is
;;;  not one of the materials (their ids in upper case, read once for the row in mats, a local
;;;  variable of Agl:QuickDrawAsmFix, only for an id that is not the id of a default material,
;;;  mt-*: a default assembly never reads them) but a Quick Draw preset's has the
;;;  material of that preset; when the preset and the layer have their own band settings, the
;;;  layer takes the scale and the origin of the hatch of the preset (Scale by width, width
;;;  factor, Origin on line, X, Y), which it used to have:
(defun Agl:QuickDrawAsmFixLayer (l / rec b)
  (if (and (= "P" (car l))
           (not (wcmatch (strcase (cadr l)) "MT-*"))
           (not (member (strcase (cadr l))
                        (cond (mats) ((setq mats (mapcar '(lambda (m) (strcase (car m))) (Remote>>Agl:MaterialRead)))))
                )
           )
           (setq rec (Agl:QuickDrawGet (cadr l)))
      )
    (progn
      (setq b (nth 4 l))
      (if (and (= "1" (car b)) (= "1" (nth *qd:bandon* rec)))
        (setq b (append (Agl:LM:sublst b 0 9) (mapcar '(lambda (i) (nth i rec)) '(9 10 11 16 12)))
              l (Remote>>Agl:ListSubst l 4 b)
        )
      )
      (Remote>>Agl:ListSubst l 1 (nth 3 rec))
    )
    l
  )
)

;;;  The assembly preset of the assembly v of a preset (its column 38, the column 60 of its
;;;  material): the row of that id, nil when it no longer exists; in a preset of an older file,
;;;  the layers themselves (they hold ":", see Agl:QuickDrawAsmMigrate), as a row of their own
;;;  (see Agl:QuickDrawAsmFix). Then its layers (a text, see Remote>>Agl:MaterialLayers; ""
;;;  without it) and its lines ((border-lines dividing-lines), see Remote>>Agl:MaterialLines):
(defun Agl:QuickDrawAsmRow (v)
  (cond
    ((/= 'STR (type v)) nil)
    ((vl-string-search ":" v) (Agl:QuickDrawAsmFix (list "" "" "" v)))
    ((= "" v) nil)
    ((Agl:QuickDrawAsmGet v))
  )
)

;;; Return the layers of the assembly v (a text, see Remote>>Agl:MaterialLayers), "" without it.
(defun Agl:QuickDrawAsmLayers (v / a)
  (cond ((if (setq a (Agl:QuickDrawAsmRow v)) (nth 3 a))) (""))
)

;;; Return the lines of the assembly v: (border-lines dividing-lines).
(defun Agl:QuickDrawAsmLines (v / a)
  (setq a (Agl:QuickDrawAsmRow v))
  (list (Remote>>Agl:MaterialLines (if a (nth 4 a))) (Remote>>Agl:MaterialLines (if a (nth 5 a))))
)

;;;  The presets of an older file with the layers of their assembly in their column 38 get an
;;;  assembly preset of their own (named after the preset, in its group, its layers read as
;;;  materials, see Agl:QuickDrawAsmOld; one with the same layers is used again), its id in
;;;  their column 38. Both files saved now (when the Quick Draw window opens): a file that
;;;  cannot be written leaves them as they were (their layers still drawn, see
;;;  Agl:QuickDrawAsmLayers), and the assembly saved is found again the next time:
(defun Agl:QuickDrawAsmMigrate (/ rows asms new olds l a n i nam)
  (setq rows (Agl:QuickDrawRead))
  (if (vl-some '(lambda (r) (vl-string-search ":" (nth *qd:layerscol* r))) rows)
    (progn
      ;;  (as they are written: the default assemblies in millimetres)
      (setq asms (Remote>>Agl:PresetRead "QuickDrawAssembly" (Agl:QuickDrawAsmDefs) 'Agl:QuickDrawAsmFix))
      (foreach r rows
        (setq l (nth *qd:layerscol* r))
        (if (vl-string-search ":" l)
          (progn
            ;;  (the layers as an assembly reads them, to find the one that has them:)
            (setq a    (Agl:QuickDrawAsmOld r)
                  olds (cons (cons l (nth 3 a)) olds)
            )
            (if (not (vl-some '(lambda (x) (= (nth 3 a) (nth 3 x))) asms))
              (progn
                (setq n   (nth 2 r)
                      nam n
                      i   1
                )
                (while (vl-some '(lambda (x) (= (strcase nam) (strcase (nth 2 x)))) asms)
                  (setq nam (strcat n " (" (itoa (setq i (1+ i))) ")"))
                )
                (setq asms (append asms (list (Remote>>Agl:ListSubst a 2 nam)))
                      new  T
                )
              )
            )
          )
        )
      )
      (setq asms (Remote>>Agl:PresetIds asms))
      (if (or (not new) (Remote>>Agl:PresetWrite "QuickDrawAssembly" asms))
        (progn
          ;;  (the assemblies kept read again only when some were added:)
          (if new (setq *qd:asmcache* nil))
          (setq rows          (mapcar '(lambda (r / x)
                                         (setq l (nth *qd:layerscol* r))
                                         (if (and (vl-string-search ":" l)
                                                  (setq x (vl-some '(lambda (y) (if (= (cdr (assoc l olds)) (nth 3 y)) y)) asms))
                                             )
                                           (Remote>>Agl:ListSubst r *qd:layerscol* (car x))
                                           r
                                         )
                                       )
                                      rows
                              )
          )
          (if (Remote>>Agl:PresetWrite "QuickDraw" rows)
            (princ "\nThe assemblies of the Quick Draw presets are now assembly presets (Assembly Presets window).")
          )
        )
      )
    )
  )
)

;;;  The assembly of the preset r of an older file (the layers in its column 38) as a row of
;;;  the assemblies file (see Agl:QuickDrawAsmFix: its layers with the ids of their materials),
;;;  in the group of the preset, named after it. Its lines that no Line layer gave a key to
;;;  are the border of the preset (its layer key and overrides; off with No border), as the
;;;  assembly was outlined and its layers divided:
(defun Agl:QuickDrawAsmOld (r / a b)
  (setq a (Agl:QuickDrawAsmFix (list "" (nth 1 r) (nth 2 r) (nth *qd:layerscol* r) "" ""))
        b (cons (if (= "1" (nth *qd:noborder* r)) "0" "1")
                (mapcar '(lambda (i) (nth i r)) '(17 18 19 20 21 22 23 24 25 26 27))
          )
  )
  (foreach c '(4 5)
    (if (= "" (cadr (Remote>>Agl:MaterialLines (nth c a))))
      (setq a (Remote>>Agl:ListSubst a c (Remote>>Agl:MaterialLinesStr b)))
    )
  )
  a
)

;;;  What the Quick Draw window shows of the assembly a (an assembly preset, see
;;;  Agl:QuickDrawAsmRow; nil: none), the columns 55, 57, 58 and 59 of a preset (see
;;;  QuickDrawTab.cs of the Core): what its layers are, their width, its preview (its layers side by
;;;  side, with its lines, see Agl:QuickDrawGalleryLayers; "" without layers) and its
;;;  description (see Agl:QuickDrawLayersDesc), then its ratings (see
;;;  Agl:QuickDrawAsmRatingsText) and the description of the assembly itself:
(defun Agl:QuickDrawAsmShow (a / ls lst d r)
  ;;  (nth on nil fails in AutoCAD: a preset without an assembly gives nil)
  (setq ls  (cond ((if a (nth 3 a))) (""))
        lst (Remote>>Agl:MaterialLayers ls)
        d   (Agl:QuickDrawLayersDesc lst (if a (nth 6 a)))
        r   (if a (Agl:QuickDrawAsmRatingsText a) "")
  )
  (if (/= "" r) (setq d (strcat d (if (= "" d) "" "\n") r)))
  (if (/= "" (cond ((if a (nth 8 a))) (""))) (setq d (strcat d (if (= "" d) "" "\n\n") (nth 8 a))))
  (list (Remote>>Agl:MaterialLayersText ls)
        (Remote>>Agl:MaterialNum (apply '+ (cons 0.0 (mapcar '(lambda (l) (cond ((distof (caddr l) 2)) (0.0))) lst))))
        (if lst (Agl:QuickDrawGalleryLayers lst (list (Remote>>Agl:MaterialLines (nth 4 a)) (Remote>>Agl:MaterialLines (nth 5 a)))) "")
        d
  )
)

;;;  The ratings of the assembly a (see Agl:QuickDrawAsmFix), for its description: its
;;;  fire-resistance ratings (load-bearing, non-load-bearing), its STC and its IIC, those it
;;;  has, "" when it has none:
(defun Agl:QuickDrawAsmRatingsText (a / lst)
  (if (/= "" (cond ((nth 9 a)) (""))) (setq lst (cons (strcat "Fire-resistance rating " (Agl:QuickDrawAsmMinutes (nth 9 a))) lst)))
  (if (/= "" (cond ((nth 10 a)) (""))) (setq lst (cons (strcat (if lst "non-load-bearing " "Fire-resistance rating, non-load-bearing ") (Agl:QuickDrawAsmMinutes (nth 10 a))) lst)))
  (if (/= "" (cond ((nth 11 a)) (""))) (setq lst (cons (strcat "STC " (nth 11 a)) lst)))
  (if (/= "" (cond ((nth 12 a)) (""))) (setq lst (cons (strcat "IIC " (nth 12 a)) lst)))
  (cond ((Agl:LM:lst->str (reverse lst) ", ")) (""))
)

;;;  A rating in minutes as the code writes it: "45" -> "45 min", "60" -> "1 h", "90" -> "1.5 h":
(defun Agl:QuickDrawAsmMinutes (v / n)
  (setq n (atoi v))
  (if (and (<= 60 n) (= 0 (rem n 30)))
    (strcat (Remote>>Agl:MaterialNum (/ n 60.0)) " h")
    (strcat (itoa n) " min")
  )
)

;;;  The Assembly Presets window, opened from the Quick Draw window (its presets qd, its preset
;;;  shown r), on the assembly of r; a new assembly has its Border lines and Dividing lines on.
;;;  Shown by AggioCad.Windows.dll, its assemblies made into rows, read back, checked and saved by
;;;  AggioCad.Core.dll with no Lisp in between (Agl:AsmWindow, Installer\Windows\PresetTabs.cs and
;;;  Installer\Core\Data\AsmTab.cs, the same values as the preset engine gave, checked by the
;;;  witness files): the 860 assemblies made into rows by the Core, then given to the Lisp and by
;;;  the Lisp to the window, took most of the time of the tab. The Lisp gives it what only the
;;;  Lisp has (Agl:QuickDrawAsmCtx), reads the assemblies of an older file made of a Quick Draw
;;;  preset (status -1: Agl:QuickDrawAsmFixLayer) and shows the Preset Groups window (status 8,
;;;  then the window again on the assemblies being edited, given the groups renamed). A
;;;  materials file of DynALisp 1.1 is split first (the Core reads the files written).
;;;  Returns (id) of the assembly selected on OK (and Save), nil on Cancel:
(defun Agl:QuickDrawAsmDialog (qd r / file path tabs rows ren res sta more)
  (setq file "Agl-AssemblyPresets.xaml"
        path (Agl:WinFile file)
        tabs (Agl:WinTab-p file)
        more T
  )
  (if (Remote>>Agl:MaterialOld-p) (Remote>>Agl:MaterialMigrate))
  (cond
    ((not (and Agl:AsmWindow Agl:AsmTabPats))
     (princ "\n--> The Assembly Presets need AggioCad.Windows.dll and AggioCad.Core.dll (not blocked by SECURELOAD).")
     nil
    )
    ((not path) (princ (strcat "\n--> Window file not found: " file)) nil)
    (T
     (if tabs (setq *agl:wintab* nil))
     (while more
       (setq res  (Remote>>Agl:ManagerTimed "Window shown (Core)" 'Agl:AsmWindow (list path (Agl:QuickDrawAsmCtx path r tabs rows ren (= 8 sta))))
             sta  (car res)
             more nil
             ren  nil
       )
       (cond
         ((= -1 sta)
          (setq rows (Remote>>Agl:PresetRead "QuickDrawAssembly" (Agl:QuickDrawAsmDefs) 'Agl:QuickDrawAsmFix)
                more (if rows T)
          )
         )
         ((= 8 sta)
          (setq ren  (Remote>>Agl:GroupsDialogOf (cdr (assoc "counts" (cdr res))) nil)
                ren  (if (listp ren) ren)
                more T
          )
         )
       )
     )
     (if (= -2 sta) (princ "\n--> The materials could not be read: see Pst-DiagnosticsAggioCad."))
     ;;  Another tab of the Manager picked (see *agl:wintabs* in AggioCad.mnl):
     (if (and tabs (= *agl:wintabcode* sta)) (setq *agl:wintab* (atoi (cond ((cdr (assoc "tab" (cdr res)))) ("0")))))
     ;;  Saved: what the Lisp kept of the assemblies is made again (see Agl:CsvWrite):
     (if (assoc "written" (cdr res))
       (progn
         (setq *qd:asmcache* nil *pst:readcache* nil)
         (vl-bb-set '*agl:datawrites* (1+ (cond ((vl-bb-ref '*agl:datawrites*)) (0))))
       )
     )
     (if (and (member sta (list 1 2 *agl:wintabcode*)) (assoc "id" (cdr res))) (list (cdr (assoc "id" (cdr res)))))
    )
  )
)

;;;  What the Assembly Presets window gets from the Lisp (see Installer\Windows\PresetTabs.cs),
;;;  opened on the window file path from the Quick Draw preset r (nil: from no preset, the tab
;;;  of the Manager), with the tabs of the Manager (tabs T), the assemblies read by the Lisp
;;;  (rows, nil: by the Core), and shown again after the Preset Groups window (resume T, the
;;;  groups renamed ren): the system variables, the layer keys, the layer key of the border
;;;  and the assembly of r, the default Show group, the units of the patterns of the materials,
;;;  the tabs and the Open Docs buttons:
(defun Agl:QuickDrawAsmCtx (path r tabs rows ren resume / id)
  (setq id (if r (cond ((nth *qd:layerscol* r)) (""))))
  (append
    (list (cons "contents" *agl:contents)
          (cons "vars" (mapcar 'getvar '("CANNOSCALEVALUE" "MEASUREMENT" "INSUNITS" "LUNITS" "LUPREC" "DIMZIN")))
          (cons "keys" (mapcar 'car (Remote>>Agl:LayerKeyRead)))
          (cons "shw" (cond ((getenv "DynalispPresetShowQuickDrawAssembly")) ("")))
          (cons "pats"
                (mapcar '(lambda (p / u)
                           (setq u (Remote>>Agl:MaterialPatUnits p))
                           (list p (cond ((car u)) ("")) (cond ((cdr u)) ("")))
                         )
                        (Agl:AsmTabPats *agl:contents (getvar "DIMZIN"))
                )
          )
    )
    (if r (list (cons "border" (cond ((nth *qd:border* r)) ("")))))
    (if (and id (/= "" id) (not (vl-string-search ":" id))) (list (cons "select" id)))
    (if rows (list (cons "rows" rows)))
    (if resume (list (cons "resume" T) (cons "renames" ren)))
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

;;;  The Assembly Presets tab of the Manager (Remote\Agl-Manager.lsp): the window on its own,
;;;  opened from no Quick Draw preset; OK saves the assemblies:
(defun Agl:QuickDrawAsmManager ()
  (Agl:QuickDrawAsmDialog nil nil)
  nil
)

;;-------------------------=={ Gallery }==------------------------;;

;;  The previews of the presets, shown by the Quick Draw window and by the Quick Draw Gallery
;;  (Apps\Draw\Agl-Gallery.lsp, which uses the functions of this file): a tile for
;;  each preset, the preview of its hatch as it plots (drawn by the plugin from its pattern).
;;  qg:mats: the materials read by the gallery (those of the layers of the assemblies).

;;;  The material id of a Hatch layer of an assembly (any case), nil when it no longer exists:
;;;  among the materials read by the window (pst:mats) or the gallery (qg:mats), else read:
(defun Agl:QuickDrawGalleryMat (id / mats u)
  (setq mats (cond (pst:mats) (qg:mats)))
  ;;  (the id as it is written found at once, else in any case:)
  (cond
    ((assoc id mats))
    ((progn (setq u (strcase id)) (vl-some '(lambda (m) (if (= u (strcase (car m))) m)) mats)))
    ((Remote>>Agl:MaterialGet id))
  )
)

;;;  A band of the preview of a tile, w wide (see Remote>>Agl:MaterialBand):
(defun Agl:QuickDrawGalleryBand (kind mat w)
  (Remote>>Agl:MaterialBand kind mat w)
)

;;;  The preview of the preset x ((rec . mat), see qg:all), as the gallery and the Quick Draw
;;;  window show it: its bands (Agl:QuickDrawGalleryBands), outlined ("O*" first, see
;;;  Installer\Windows\Engine\Hatch.cs) when it has a border (an assembly never: its layers
;;;  have their own):
(defun Agl:QuickDrawGallerySpec (x)
  (strcat (if (and (/= "1" (nth *qd:noborder* (car x))) (not (Agl:QuickDrawDlgAssembly-p (car x)))) "O*" "")
          (Agl:QuickDrawGalleryBands x)
  )
)

;;;  The bands of the preview of the preset x: an assembly (Linear, its Assembly checked) as
;;;  the layers of its assembly preset (see Agl:QuickDrawGalleryLayers); any other preset as
;;;  its hatch. The bands divided by "*":
(defun Agl:QuickDrawGalleryBands (x / rec a ls)
  (setq rec (car x))
  (if (and (= "1" (nth 37 rec))
           (setq a (Agl:QuickDrawAsmRow (nth *qd:layerscol* rec)))
           (setq ls (Remote>>Agl:MaterialLayers (nth 3 a)))
      )
    (Agl:QuickDrawGalleryLayers ls (list (Remote>>Agl:MaterialLines (nth 4 a)) (Remote>>Agl:MaterialLines (nth 5 a))))
    (Agl:QuickDrawGalleryBand "P" (cdr x) 1.0)
  )
)

;;;  The layers ls of an assembly side by side (see Remote>>Agl:MaterialLayers), each band the
;;;  hatch of its own material (see Agl:QuickDrawGalleryMat; a space without Has a hatch or
;;;  for the Void material), with its lines ((border-lines dividing-lines), see
;;;  Remote>>Agl:MaterialLines): outlined ("O*" first) with Border lines, a line between two
;;;  layers with Dividing lines, a layer with a border of its own between two lines; a line
;;;  drawn once:
(defun Agl:QuickDrawGalleryLayers (ls lines / res b m)
  (foreach l ls
    (setq b   (Agl:QuickDrawGalleryBand
                (if (= "0" (car (nth 7 l))) "S" "P")
                (if (setq m (Agl:QuickDrawGalleryMat (cadr l))) (Remote>>Agl:MaterialNoHatch m nil))
                (cond ((distof (caddr l) 2)) (0.0))
              )
          res (cond
                ((= "1" (car (nth 5 l))) (append (list "L?0" b "L?0") (if (= "L?0" (car res)) (cdr res) res)))
                ((and res (= "1" (car (cadr lines))) (/= "L?0" (car res))) (cons b (cons "L?0" res)))
                ((cons b res))
              )
    )
  )
  ;;  Its faces outlined: no line of a layer there (the last one, then the first one):
  (if (and (= "1" (car (car lines))) (cdr res) (= "L?0" (car res))) (setq res (cdr res)))
  (setq res (reverse res))
  (if (and (= "1" (car (car lines))) (cdr res) (= "L?0" (car res))) (setq res (cdr res)))
  (strcat (if (= "1" (car (car lines))) "O*" "")
          (apply 'strcat (cons (car res) (mapcar '(lambda (b) (strcat "*" b)) (cdr res))))
  )
)

;;-------------------------=={ Commands }==------------------------;;

;;; Quick Draw
;;; Opens a dialog to edit, create and draw the quick draw presets.
(defun c:Agl-QuickDraw ()
  (Remote>>Agl:Manager "QuickDraw")
  (princ)
)

;#region phase

;;; Quick Draw Demolition
;;; Draws a closed outline and fills it with the demolition phase hatch.
(defun c:Pst-QuickDrawDemolition () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Demolition")))

;;; Quick Draw Not In Contract
;;; Draws a closed outline and fills it with the not in contract phase hatch.
(defun c:Pst-QuickDrawNotInContract () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-NotInContract")))

;;; Quick Draw Existing
;;; Draws a closed outline and fills it with the existing phase background screen.
(defun c:Pst-QuickDrawExisting () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Existing")))
;#endregion
;#region section

;;; Quick Draw Concrete
;;; Draws a closed outline and fills it with the concrete section hatch.
(defun c:Pst-QuickDrawConcrete () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Concrete")))

;;; Quick Draw Lightweight Concrete
;;; Draws a closed outline and fills it with the lightweight concrete section hatch.
(defun c:Pst-QuickDrawLightweightConcrete () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-LightweightConcrete")))

;;; Quick Draw Mortar
;;; Draws a closed outline and fills it with the mortar section hatch.
(defun c:Pst-QuickDrawMortar () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Mortar")))

;;; Quick Draw Brick
;;; Draws a closed outline and fills it with the brick section hatch.
(defun c:Pst-QuickDrawBrick () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Brick")))

;;; Quick Draw Stone
;;; Draws a closed outline and fills it with the stone section hatch.
(defun c:Pst-QuickDrawStone () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Stone")))

;;; Quick Draw CMU
;;; Draws a closed outline and fills it with the concrete masonry unit section hatch.
(defun c:Pst-QuickDrawCMU () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-CMU")))

;;; Quick Draw Firebrick
;;; Draws a closed outline and fills it with the firebrick section hatch.
(defun c:Pst-QuickDrawFirebrick () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Firebrick")))

;;; Quick Draw Marble
;;; Draws a closed outline and fills it with the marble section hatch.
(defun c:Pst-QuickDrawMarble () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Marble")))

;;; Quick Draw Grout
;;; Draws a closed outline and fills it with the grout section hatch.
(defun c:Pst-QuickDrawGrout () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Grout")))

;;; Quick Draw Iron
;;; Draws a closed outline and fills it with the iron section hatch.
(defun c:Pst-QuickDrawIron () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Iron")))

;;; Quick Draw Steel
;;; Draws a closed outline and fills it with the steel section hatch.
(defun c:Pst-QuickDrawSteel () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Steel")))

;;; Quick Draw Bronze
;;; Draws a closed outline and fills it with the bronze section hatch.
(defun c:Pst-QuickDrawBronze () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Bronze")))

;;; Quick Draw Lead
;;; Draws a closed outline and fills it with the lead section hatch.
(defun c:Pst-QuickDrawLead () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Lead")))

;;; Quick Draw Aluminium
;;; Draws a closed outline and fills it with the aluminium section hatch.
(defun c:Pst-QuickDrawAluminium () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Aluminium")))

;;; Quick Draw Plywood
;;; Draws a closed outline and fills it with the plywood section hatch.
(defun c:Pst-QuickDrawPlywood () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Plywood")))

;;; Quick Draw Wood Plank
;;; Draws a closed outline and fills it with the wood plank section hatch.
(defun c:Pst-QuickDrawWoodPlank () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-WoodPlank")))

;;; Quick Draw Wood Frame
;;; Draws a closed outline and fills it with the wood framing section hatch.
(defun c:Pst-QuickDrawWoodFrame () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-WoodFrame")))

;;; Quick Draw Particleboard
;;; Draws a closed outline and fills it with the particleboard section hatch.
(defun c:Pst-QuickDrawParticleboard () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Particleboard")))

;;; Quick Draw Hardboard
;;; Draws a closed outline and fills it with the hardboard section hatch.
(defun c:Pst-QuickDrawHardboard () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Hardboard")))

;;; Quick Draw Plastic
;;; Draws a closed outline and fills it with the plastic section hatch.
(defun c:Pst-QuickDrawPlastic () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Plastic")))

;;; Quick Draw Loose Insulation
;;; Draws a closed outline and fills it with the loose fill insulation section hatch.
(defun c:Pst-QuickDrawLooseInsulation () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-LooseInsulation")))

;;; Quick Draw Spray Insulation
;;; Draws a closed outline and fills it with the spray foam insulation section hatch.
(defun c:Pst-QuickDrawSprayInsulation () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-SprayInsulation")))

;;; Quick Draw Rigid Insulation
;;; Draws a closed outline and fills it with the rigid insulation section hatch.
(defun c:Pst-QuickDrawRigidInsulation () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-RigidInsulation")))

;;; Quick Draw Gypsum
;;; Draws a closed outline and fills it with the gypsum board section hatch.
(defun c:Pst-QuickDrawGypsum () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Gypsum")))

;;; Quick Draw Plaster
;;; Draws a closed outline and fills it with the plaster section hatch.
(defun c:Pst-QuickDrawPlaster () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Plaster")))

;;; Quick Draw Compacted Soil
;;; Draws a closed outline and fills it with the compacted soil section hatch.
(defun c:Pst-QuickDrawCompactedSoil () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-CompactedSoil")))

;;; Quick Draw Topsoil
;;; Draws a closed outline and fills it with the topsoil section hatch.
(defun c:Pst-QuickDrawTopsoil () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Topsoil")))

;;; Quick Draw Undisturbed Soil
;;; Draws a closed outline and fills it with the undisturbed soil section hatch.
(defun c:Pst-QuickDrawUndisturbedSoil () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-UndisturbedSoil")))

;;; Quick Draw Sand
;;; Draws a closed outline and fills it with the sand section hatch.
(defun c:Pst-QuickDrawSand () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Sand")))

;;; Quick Draw Asphalt
;;; Draws a closed outline and fills it with the asphalt section hatch.
(defun c:Pst-QuickDrawAsphalt () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Asphalt")))

;;; Quick Draw Gravel
;;; Draws a closed outline and fills it with the gravel section hatch.
(defun c:Pst-QuickDrawGravel () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-Gravel")))

;;; Quick Draw Crushed Stone
;;; Draws a closed outline and fills it with the crushed stone section hatch.
(defun c:Pst-QuickDrawCrushedStone () (Agl:QuickDrawRun (Agl:QuickDrawGet "qd-CrushedStone")))
;#endregion
