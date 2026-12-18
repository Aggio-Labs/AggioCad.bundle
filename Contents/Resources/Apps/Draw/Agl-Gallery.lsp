;; Quick Draw Gallery - Draw a Quick Draw or Quick Shape preset picked by its look, from a gallery of tiles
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

;;-------------------------=={ Gallery }==------------------------;;

;;  The Gallery window (Agl-Gallery, Res\Agl-Gallery.xaml, shown by
;;  AggioCad.Windows.dll), only to draw: the presets are set in the Quick Draw and Quick Shape
;;  tabs of the Manager (Agl-QuickDraw, Agl-QuickShape). Two tabs, Quick Draw and Quick Shape
;;  (shown when Quick Shape is turned on), a gallery each: a tile for each preset, the preview
;;  of its hatch as it plots (drawn by the plugin from its pattern, see
;;  Agl:QuickDrawGallerySpec), its name and its group under it. The group picked and the text
;;  searched filter the tiles in the window itself; a method clicked draws a Quick Draw preset,
;;  a tile clicked a Quick Shape preset.
;;  It reads, previews and draws the presets with the functions of Quick Draw
;;  (Apps\Draw\Agl-QuickDraw.lsp, *qdg:quickdraw*), loaded first (see Agl:QuickDrawGalleryNeeds),
;;  and of Quick Shape (*qdg:quickshape*, see Agl:QuickDrawGalleryShapes-p).
;;  *qd:gallerygroup*: the group to open on, set by a macro ((setq *qd:gallerygroup* "Section")
;;  Agl-Gallery; the ribbon has one Gallery button, without list), used once, on the
;;  Quick Draw tab; else the tab and the group shown last (*qd:gallerytab*,
;;  *qd:gallerylast*, *qd:galleryshapelast*, for the session).
;;  The functions below use the local variables of Agl:QuickDrawGallery: qg:all, the presets
;;  ((rec . mat) ...), mat: the material of the preset with its behaviors and border (see
;;  Agl:QuickDrawMat), and qg:mats, the materials (those of the layers of the assemblies);
;;  qg:shps, the Quick Shape presets ((rec . mat) ...), nil when Quick Shape is turned off.

;;  The Apps file of Quick Draw, whose functions the gallery uses:
(setq *qdg:quickdraw* "AggioCad\\Apps\\Draw\\Agl-QuickDraw.lsp")

;;;  T once the functions of Quick Draw are defined: Quick Draw turned on in the Startup Suite
;;;  (asked to turn it on when it is off, never loaded without asking), then loaded when its
;;;  functions are not defined yet (an App turned on is only autoloaded):
(defun Agl:QuickDrawGalleryNeeds ()
  (cond
    (Agl:QuickDrawGallerySpec T)
    ((not (or (Agl:SuiteFileOn-p *qdg:quickdraw*)
              (and (Agl:SuiteAsk (list "Quick Draw (Agl-QuickDraw) is turned off in the Startup Suite."
                                       "The gallery draws its presets: turn it on and load it?"
                                 )
                                 "Yes"
                                 "No"
                   )
                   (Agl:SuiteFileOn *qdg:quickdraw*)
              )
          )
     )
     (princ "\nThe Quick Draw Gallery needs Quick Draw (Agl-QuickDraw), turned off in the Startup Suite (Agl-Suite).")
     nil
    )
    ((and (Agl:SuiteFileLoad *qdg:quickdraw*) Agl:QuickDrawGallerySpec) T)
    (T (princ (strcat "\nThe Quick Draw Gallery: " *qdg:quickdraw* " could not be loaded.")) nil)
  )
)

;;  The Apps file of Quick Shape, whose presets the Quick Shape tab shows:
(setq *qdg:quickshape* "AggioCad\\Apps\\Draw\\Agl-QuickShape.lsp")

;;;  T when the Quick Shape tab is shown: Quick Shape turned on in the Startup Suite (never
;;;  asked: turned off, its tab is not shown), loaded when its functions are not defined yet:
(defun Agl:QuickDrawGalleryShapes-p ()
  (cond
    ((not (Agl:SuiteFileOn-p *qdg:quickshape*)) nil)
    (Agl:QuickShapeRun T)
    ((and (Agl:SuiteFileLoad *qdg:quickshape*) Agl:QuickShapeRun) T)
  )
)

;;;  The group of the groups gs matching g (a macro gives a default group): the same name
;;;  (any case), else one starting with it or that it starts with ("Floor" -> "Floors"):
(defun Agl:QuickDrawGalleryMatch (g gs / u)
  (setq u (strcase g))
  (cond
    ((vl-some '(lambda (x) (if (= u (strcase x)) x)) gs))
    ((vl-some '(lambda (x) (if (or (wcmatch (strcase x) (strcat u "*")) (wcmatch u (strcat (strcase x) "*"))) x)) gs))
  )
)

;;;  The items of the Group list of the presets lst ((rec . mat) ...): All, then every group
;;;  (see Remote>>Agl:Groups), also the ones without a preset (the gallery shows a pill only
;;;  for a group with presets), a group typed in the presets file that is not one of them, then
;;;  Recent when presets of lst were drawn in this session (of Quick Shape when qg:shape is not
;;;  nil, see Agl:QuickDrawGalleryRank):
(defun Agl:QuickDrawGalleryGroups (lst qg:shape / res)
  (setq res (reverse (Remote>>Agl:Groups)))
  (foreach x lst
    (if (not (member (strcase (nth 1 (car x))) (mapcar 'strcase res))) (setq res (cons (nth 1 (car x)) res)))
  )
  ;;  Recent last, when presets of the gallery were drawn in this session:
  (setq res (cons "All" (reverse res)))
  (if (vl-some '(lambda (x) (Agl:QuickDrawGalleryRank (car x))) lst)
    (append res (list "Recent"))
    res
  )
)

;;;  The rank of the preset rec among the presets drawn last ("1": the last one), nil when it
;;;  is not one of them: of Quick Draw (Agl:QuickDrawRecent), or of Quick Shape when qg:shape
;;;  is not nil (Agl:QuickShapeRecent):
(defun Agl:QuickDrawGalleryRank (rec / u i)
  (setq u (strcase (car rec))
        i (vl-position u (mapcar 'strcase (if qg:shape (Agl:QuickShapeRecent) (Agl:QuickDrawRecent))))
  )
  (if i (itoa (1+ i)))
)

;;;  The kind of the preset x ((rec . mat), see qg:all), for the kind pills of the gallery:
;;;  Assembly, else the type of its material (Drafting, Model, see *mt:types*):
(defun Agl:QuickDrawGalleryKind (x)
  (cond
    ((Agl:QuickDrawDlgAssembly-p (car x)) "Assembly")
    ((= "Model" (nth 63 (cdr x))) "Model")
    ("Drafting")
  )
)

;;;  The methods the preset rec can be drawn with, for the method pills of the gallery: Linear
;;;  and Offset for an assembly (its layers are bands), else Ask when drawn ("") and every
;;;  method of *qd:modes*:
(defun Agl:QuickDrawGalleryMethods (rec)
  (if (Agl:QuickDrawDlgAssembly-p rec)
    '("Linear" "Offset")
    (cons "" (mapcar 'car *qd:modes*))
  )
)

;;;  The hatch preset the preset rec is drawn with, its right-click menu of the gallery editing
;;;  it (both: the hatch presets and the materials, see Remote>>Agl:MaterialBoth): that of its
;;;  material for its view (see Remote>>Agl:MaterialHatchPresetAs); "" for an assembly (each of
;;;  its layers a material), a preset drawn without hatch, or a material without hatch preset:
(defun Agl:QuickDrawGalleryHatch (rec both / m h)
  (cond
    ((Agl:QuickDrawDlgAssembly-p rec) "")
    ((Agl:QuickDrawNoHatch-p rec) "")
    ((and (setq m (assoc (nth 3 rec) (cadr both)))
          (setq h (Remote>>Agl:MaterialHatchPresetAs m (car both) (nth *qd:view* rec)))
     )
     (car h)
    )
    ("")
  )
)

;;;  The hatch preset of the Quick Shape preset rec, as Agl:QuickDrawGalleryHatch (a shape
;;;  always has its hatch): that of its material for its view, "" when it has none:
(defun Agl:QuickDrawGalleryShapeHatch (rec both / m h)
  (if (and (setq m (assoc (nth 3 rec) (cadr both)))
           (setq h (Remote>>Agl:MaterialHatchPresetAs m (car both) (nth *qs:view* rec)))
      )
    (car h)
    ""
  )
)

;;;  The Quick Shape presets read, each with its material for its view and its border (see
;;;  Agl:QuickShapeMat): ((rec . mat) ...), views the materials joined to their Cut and their
;;;  Surface (see Remote>>Agl:MaterialReadViews); a preset whose material no longer exists is
;;;  left out:
(defun Agl:QuickDrawGalleryShapes (views / res mat)
  (foreach r (Agl:QuickShapeRead)
    (if (setq mat (assoc (nth 3 r) (if (= "Surface" (nth *qs:view* r)) (cadr views) (car views))))
      (setq res (cons (cons r (Agl:QuickShapeMat mat r)) res))
    )
  )
  (reverse res)
)

;;;  The scales of the Scale list of the gallery: those of the scale list of the drawing
;;;  (ACAD_SCALELIST, in its order, without the scales of the xrefs), each (name . drawing
;;;  scale), 1:50 -> ("1:50" . 50.0); the annotation scale of the drawing (CANNOSCALE) added
;;;  when it is not one of them:
(defun Agl:QuickDrawGalleryScales (/ d e res nm p u)
  (if (setq d (dictsearch (namedobjdict) "ACAD_SCALELIST"))
    (foreach x d
      (if (and (= 350 (car x))
               (setq e (entget (cdr x)))
               (setq nm (cdr (assoc 300 e)))
               (not (wcmatch (strcase nm) "*_XREF*"))
               (setq p (cdr (assoc 140 e)) u (cdr (assoc 141 e)))
               (< 0 p) (< 0 u)
               (not (assoc nm res))
          )
        (setq res (cons (cons nm (/ u (float p))) res))
      )
    )
  )
  (setq res (reverse res)
        nm  (getvar "CANNOSCALE")
  )
  (if (and nm (not (assoc nm res)))
    (setq res (cons (cons nm (Remote>>Agl:MaterialDrawScale)) res))
  )
  res
)

;;;  The previews of the presets qg:all (see Agl:QuickDrawGallerySpec) and of qg:shps (their
;;;  shape, the closed outlines of its block (Agl:QuickShapeGeomSpec), hatched with their
;;;  material and outlined: a shape always has its border), (quick-draw
;;;  quick-shape), made at a drawing scale other than 1 (*mt:drawscaleat*, see
;;;  Remote>>Agl:MaterialDrawScale): that of the drawing, or 2 in a drawing at 1:1. The window
;;;  shows them at the scale picked in its Scale list (Scale of
;;;  Installer\Windows\Engine\Gallery.cs), the hatches that keep their size on paper (scale 1
;;;  in their band) as they are:
(defun Agl:QuickDrawGallerySpecs (ds)
  ((lambda (*mt:drawscaleat*)
     (list (mapcar 'Agl:QuickDrawGallerySpec qg:all)
           (mapcar '(lambda (x)
                      (strcat "O*" (Agl:QuickShapeGeomSpec (nth 4 (car x))) (Remote>>Agl:MaterialBand "P" (cdr x) 1.0))
                    )
                   qg:shps
           )
     )
   )
    (if (equal ds 1.0 1e-9) 2.0 ds)
  )
)

;;;  The tile of a preset for the list of a gallery: its fields divided by tabs (see
;;;  Installer\Windows\Engine\Gallery.cs):
(defun Agl:QuickDrawGalleryTile (fields)
  (Agl:LM:lst->str fields "\t")
)

;;;  The Gallery window, only to draw (the presets are set in the Quick Draw and Quick Shape
;;;  windows of the Manager), on the tab shown last (Quick Draw when a macro asks a group, or
;;;  when Quick Shape is turned off). Returns what to draw: (Agl:QuickDrawRun rec) for the
;;;  Quick Draw preset whose method was clicked (or double-clicked: its default method), with
;;;  that method; (Agl:QuickShapeRun rec) for the Quick Shape preset clicked (status 6); nil
;;;  when closed. Edit hatch preset, in the right-click menu of a tile (status 3 in Quick Draw,
;;;  7 in Quick Shape), opens the Manager on the hatch preset of that preset
;;;  (Remote>>Agl:ManagerOn) and returns nil:
(defun Agl:QuickDrawGallery (/ qg:all qg:grps qg:mats qg:hids qg:shps qg:sgrps qg:shids g sg mat mats views res sta
                               i m scl ds specs tab sl
                            )
  ;;  The materials read once (Remote>>Agl:MaterialGet would read the file for each preset),
  ;;  joined to their Cut and to their Surface (each preset its view; the layers of the
  ;;  assemblies their Cut, qg:mats):
  (setq views   (Remote>>Agl:MaterialReadViews)
        qg:mats (car views)
  )
  (foreach r (Agl:QuickDrawRead)
    (if (setq mat (assoc (nth 3 r) (if (= "Surface" (nth *qd:view* r)) (cadr views) (car views))))
      (setq qg:all (cons (cons r (Agl:QuickDrawMat mat r)) qg:all))
    )
  )
  (setq qg:all  (reverse qg:all)
        qg:grps (Agl:QuickDrawGalleryGroups qg:all nil)
        g       *qd:gallerygroup*
        mats    (Remote>>Agl:MaterialBoth)
        qg:hids (mapcar '(lambda (x) (Agl:QuickDrawGalleryHatch (car x) mats)) qg:all)
        ;;  The Scale list, on the scale of the drawing:
        scl     (Agl:QuickDrawGalleryScales)
        ds      (Remote>>Agl:MaterialDrawScale)
        sl      (mapcar '(lambda (s) (Remote>>Agl:MaterialNumP (cdr s) 8)) scl)
  )
  ;;  The Quick Shape presets, when Quick Shape is turned on (its tab shown):
  (if (Agl:QuickDrawGalleryShapes-p)
    (setq qg:shps  (Agl:QuickDrawGalleryShapes views)
          qg:sgrps (Agl:QuickDrawGalleryGroups qg:shps T)
          qg:shids (mapcar '(lambda (x) (Agl:QuickDrawGalleryShapeHatch (car x) mats)) qg:shps)
          sg       (cond ((Agl:QuickDrawGalleryMatch (cond (*qd:galleryshapelast*) ("All")) qg:sgrps)) ("All"))
    )
  )
  (setq specs (Agl:QuickDrawGallerySpecs ds)
        ;;  The tab: Quick Draw when a macro asks a group, else the one shown last:
        tab   (and qg:sgrps (not g) (= "QuickShape" *qd:gallerytab*))
  )
  ;;  The group asked by a macro (once), else the one shown last:
  (setq *qd:gallerygroup* nil
        g                 (cond
                            ((not g) (cond ((Agl:QuickDrawGalleryMatch (cond (*qd:gallerylast*) ("All")) qg:grps)) ("All")))
                            ((Agl:QuickDrawGalleryMatch g qg:grps))
                            (T (princ (strcat "\nNo Quick Draw group " g ": all the presets are shown.")) "All")
                          )
        res               (Agl:WinShow "Agl-Gallery.xaml"
                                       (append (Agl:WinList "grp" qg:grps (cond ((vl-position g qg:grps)) (0)))
                                               ;;  The order of the tiles, the one picked last (Recent first):
                                               (Agl:WinList "srt" '("Recent" "Name" "Type") (cond (*qd:gallerysort*) (0)))
                                               (Agl:WinList "scl" (mapcar 'car scl) (cond ((vl-position (assoc (getvar "CANNOSCALE") scl) scl)) (0)))
                                               ;;  The tabs (shown when Quick Shape is turned on):
                                               (list (cons "hasqs" (if qg:sgrps "1" "0"))
                                                     (cons "tqd" (if tab "0" "1"))
                                                     (cons "tqs" (if tab "1" "0"))
                                                     (cons "gal/scales/list" sl)
                                                     (cons "gal/kinds/list" '("Drafting" "Model" "Assembly"))
                                                     ;;  The methods: value, label, tooltip:
                                                     (cons "gal/methods/list"
                                                           (cons "\tAsk\tAsk when drawn"
                                                                 (mapcar '(lambda (x) (strcat (car x) "\t" (car x) "\t" (cadr x))) *qd:modes*)
                                                           )
                                                     )
                                                     (cons "gal/list"
                                                           (mapcar '(lambda (x h s)
                                                                      (Agl:QuickDrawGalleryTile
                                                                        (list (nth 2 (car x)) (nth 1 (car x)) s
                                                                              (cond ((Agl:QuickDrawGalleryRank (car x))) (""))
                                                                              (Agl:QuickDrawGalleryKind x)
                                                                              (Agl:LM:lst->str (Agl:QuickDrawGalleryMethods (car x)) ",")
                                                                              (nth 4 (car x))
                                                                              h
                                                                        )
                                                                      )
                                                                    )
                                                                   qg:all
                                                                   qg:hids
                                                                   (car specs)
                                                           )
                                                     )
                                               )
                                               ;;  The Quick Shape tab: its groups and a tile for
                                               ;;  each preset (no rank, kind or method):
                                               (if qg:sgrps
                                                 (append (Agl:WinList "sgrp" qg:sgrps (cond ((vl-position sg qg:sgrps)) (0)))
                                                         (list (cons "shp/scales/list" sl)
                                                               (cons "shp/list"
                                                                     (mapcar '(lambda (x h s)
                                                                                (Agl:QuickDrawGalleryTile
                                                                                  (list (nth 2 (car x)) (nth 1 (car x)) s
                                                                                        ((lambda (qg:shape) (cond ((Agl:QuickDrawGalleryRank (car x))) (""))) T)
                                                                                        "" "" "" h
                                                                                  )
                                                                                )
                                                                              )
                                                                             qg:shps
                                                                             qg:shids
                                                                             (cadr specs)
                                                                     )
                                                               )
                                                         )
                                                 )
                                               )
                                       )
                          )
  )
  (if res
    (setq sta              (car res)
          *qd:gallerylast* (nth (Agl:WinIdx res "grp") qg:grps)
          *qd:gallerytab*  (if (Agl:WinOn-p res "tqs") "QuickShape" "QuickDraw")
          *qd:gallerysort* (Agl:WinIdx res "srt")
          i                (atoi (cond ((Agl:WinGet res (if (member sta '(6 7)) "shp" "gal"))) ("-1")))
          m                (Agl:WinGet res "gal.method")
    )
  )
  (if (and res qg:sgrps) (setq *qd:galleryshapelast* (nth (Agl:WinIdx res "sgrp") qg:sgrps)))
  (cond
    ;;  Edit hatch preset: the Manager on it (modeless: the gallery ends there):
    ((and (= 3 sta) (<= 0 i) (< i (length qg:all)) (/= "" (nth i qg:hids)))
     (Remote>>Agl:ManagerOn "HatchPresets" (nth i qg:hids))
     nil
    )
    ((and (= 7 sta) (<= 0 i) (< i (length qg:shps)) (/= "" (nth i qg:shids)))
     (Remote>>Agl:ManagerOn "HatchPresets" (nth i qg:shids))
     nil
    )
    ;;  A Quick Shape preset clicked:
    ((and (= 6 sta) (<= 0 i) (< i (length qg:shps)))
     (list 'Agl:QuickShapeRun (car (nth i qg:shps)))
    )
    ((and (= 1 sta) (<= 0 i) (< i (length qg:all)))
     ;;  The method picked, when the preset can be drawn with it (else its own):
     (list 'Agl:QuickDrawRun
           (if (and m (member m (Agl:QuickDrawGalleryMethods (car (nth i qg:all)))))
             (Remote>>Agl:ListSubst (car (nth i qg:all)) 4 m)
             (car (nth i qg:all))
           )
     )
    )
  )
)

;;-------------------------=={ Commands }==------------------------;;

;;; Quick Draw Gallery
;;; Opens the gallery of the quick draw and quick shape presets, and draws the one
;;; clicked.
(defun c:Agl-Gallery (/ run)
  (if (and (Agl:QuickDrawGalleryNeeds) (setq run (Agl:QuickDrawGallery))) (apply (car run) (cdr run)))
  (princ)
)

(princ)
