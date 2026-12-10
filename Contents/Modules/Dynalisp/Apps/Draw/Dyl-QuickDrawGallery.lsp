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

;;  The Gallery window (Dyl-QuickDrawGallery, Res\Dyl-QuickDrawGallery.xaml, shown by
;;  DynALisp.Windows.dll), only to draw: the presets are set in the Quick Draw and Quick Shape
;;  tabs of the Manager (Dyl-QuickDraw, Dyl-QuickShape). Two tabs, Quick Draw and Quick Shape
;;  (shown when Quick Shape is turned on), a gallery each: a tile for each preset, the preview
;;  of its hatch as it plots (drawn by the plugin from its pattern, see
;;  Dyl:QuickDrawGallerySpec), its name and its group under it. The group picked and the text
;;  searched filter the tiles in the window itself; a method clicked draws a Quick Draw preset,
;;  a tile clicked a Quick Shape preset.
;;  It reads, previews and draws the presets with the functions of Quick Draw
;;  (Apps\Draw\Dyl-QuickDraw.lsp, *qdg:quickdraw*), loaded first (see Dyl:QuickDrawGalleryNeeds),
;;  and of Quick Shape (*qdg:quickshape*, see Dyl:QuickDrawGalleryShapes-p).
;;  *qd:gallerygroup*: the group to open on, set by a macro ((setq *qd:gallerygroup* "Section")
;;  Dyl-QuickDrawGallery; the ribbon has one Gallery button, without list), used once, on the
;;  Quick Draw tab; else the tab and the group shown last (*qd:gallerytab*,
;;  *qd:gallerylast*, *qd:galleryshapelast*, for the session).
;;  The functions below use the local variables of Dyl:QuickDrawGallery: qg:all, the presets
;;  ((rec . mat) ...), mat: the material of the preset with its behaviors and border (see
;;  Dyl:QuickDrawMat), and qg:mats, the materials (those of the layers of the assemblies);
;;  qg:shps, the Quick Shape presets ((rec . mat) ...), nil when Quick Shape is turned off.

;;  The Apps file of Quick Draw, whose functions the gallery uses:
(setq *qdg:quickdraw* "Dynalisp\\Apps\\Draw\\Dyl-QuickDraw.lsp")

;;  T once the functions of Quick Draw are defined: Quick Draw turned on in the Startup Suite
;;  (asked to turn it on when it is off, never loaded without asking), then loaded when its
;;  functions are not defined yet (an App turned on is only autoloaded):
(defun Dyl:QuickDrawGalleryNeeds ()
  (cond
    (Dyl:QuickDrawGallerySpec T)
    ((not (or (Dyl:SuiteFileOn-p *qdg:quickdraw*)
              (and (Dyl:SuiteAsk (list "Quick Draw (Dyl-QuickDraw) is turned off in the Startup Suite."
                                       "The gallery draws its presets: turn it on and load it?"
                                 )
                                 "Yes"
                                 "No"
                   )
                   (Dyl:SuiteFileOn *qdg:quickdraw*)
              )
          )
     )
     (princ "\nThe Quick Draw Gallery needs Quick Draw (Dyl-QuickDraw), turned off in the Startup Suite (Dyl-Suite).")
     nil
    )
    ((and (Dyl:SuiteFileLoad *qdg:quickdraw*) Dyl:QuickDrawGallerySpec) T)
    (T (princ (strcat "\nThe Quick Draw Gallery: " *qdg:quickdraw* " could not be loaded.")) nil)
  )
)

;;  The Apps file of Quick Shape, whose presets the Quick Shape tab shows:
(setq *qdg:quickshape* "Dynalisp\\Apps\\Draw\\Dyl-QuickShape.lsp")

;;  T when the Quick Shape tab is shown: Quick Shape turned on in the Startup Suite (never
;;  asked: turned off, its tab is not shown), loaded when its functions are not defined yet:
(defun Dyl:QuickDrawGalleryShapes-p ()
  (cond
    ((not (Dyl:SuiteFileOn-p *qdg:quickshape*)) nil)
    (Dyl:QuickShapeRun T)
    ((and (Dyl:SuiteFileLoad *qdg:quickshape*) Dyl:QuickShapeRun) T)
  )
)

;;  The group of the groups gs matching g (a macro gives a default group): the same name
;;  (any case), else one starting with it or that it starts with ("Floor" -> "Floors"):
(defun Dyl:QuickDrawGalleryMatch (g gs / u)
  (setq u (strcase g))
  (cond
    ((vl-some '(lambda (x) (if (= u (strcase x)) x)) gs))
    ((vl-some '(lambda (x) (if (or (wcmatch (strcase x) (strcat u "*")) (wcmatch u (strcat (strcase x) "*"))) x)) gs))
  )
)

;;  The items of the Group list of the presets lst ((rec . mat) ...): All, then every group
;;  (see Remote>>Dyl:Groups), also the ones without a preset (the gallery shows a pill only
;;  for a group with presets), a group typed in the presets file that is not one of them, then
;;  Recent when presets of lst were drawn in this session (of Quick Shape when qg:shape is not
;;  nil, see Dyl:QuickDrawGalleryRank):
(defun Dyl:QuickDrawGalleryGroups (lst qg:shape / res)
  (setq res (reverse (Remote>>Dyl:Groups)))
  (foreach x lst
    (if (not (member (strcase (nth 1 (car x))) (mapcar 'strcase res))) (setq res (cons (nth 1 (car x)) res)))
  )
  ;;  Recent last, when presets of the gallery were drawn in this session:
  (setq res (cons "All" (reverse res)))
  (if (vl-some '(lambda (x) (Dyl:QuickDrawGalleryRank (car x))) lst)
    (append res (list "Recent"))
    res
  )
)

;;  The rank of the preset rec among the presets drawn last ("1": the last one), nil when it
;;  is not one of them: of Quick Draw (Dyl:QuickDrawRecent), or of Quick Shape when qg:shape
;;  is not nil (Dyl:QuickShapeRecent):
(defun Dyl:QuickDrawGalleryRank (rec / u i)
  (setq u (strcase (car rec))
        i (vl-position u (mapcar 'strcase (if qg:shape (Dyl:QuickShapeRecent) (Dyl:QuickDrawRecent))))
  )
  (if i (itoa (1+ i)))
)

;;  The kind of the preset x ((rec . mat), see qg:all), for the kind pills of the gallery:
;;  Assembly, else the type of its material (Drafting, Model, see *mt:types*):
(defun Dyl:QuickDrawGalleryKind (x)
  (cond
    ((Dyl:QuickDrawDlgAssembly-p (car x)) "Assembly")
    ((= "Model" (nth 63 (cdr x))) "Model")
    ("Drafting")
  )
)

;;  The methods the preset rec can be drawn with, for the method pills of the gallery: Linear
;;  and Offset for an assembly (its layers are bands), else Ask when drawn ("") and every
;;  method of *qd:modes*:
(defun Dyl:QuickDrawGalleryMethods (rec)
  (if (Dyl:QuickDrawDlgAssembly-p rec)
    '("Linear" "Offset")
    (cons "" (mapcar 'car *qd:modes*))
  )
)

;;  The hatch preset the preset rec is drawn with, its right-click menu of the gallery editing
;;  it (both: the hatch presets and the materials, see Remote>>Dyl:MaterialBoth): that of its
;;  material for its view (see Remote>>Dyl:MaterialHatchPresetAs); "" for an assembly (each of
;;  its layers a material), a preset drawn without hatch, or a material without hatch preset:
(defun Dyl:QuickDrawGalleryHatch (rec both / m h)
  (cond
    ((Dyl:QuickDrawDlgAssembly-p rec) "")
    ((Dyl:QuickDrawNoHatch-p rec) "")
    ((and (setq m (assoc (nth 3 rec) (cadr both)))
          (setq h (Remote>>Dyl:MaterialHatchPresetAs m (car both) (nth *qd:view* rec)))
     )
     (car h)
    )
    ("")
  )
)

;;  The hatch preset of the Quick Shape preset rec, as Dyl:QuickDrawGalleryHatch (a shape
;;  always has its hatch): that of its material for its view, "" when it has none:
(defun Dyl:QuickDrawGalleryShapeHatch (rec both / m h)
  (if (and (setq m (assoc (nth 3 rec) (cadr both)))
           (setq h (Remote>>Dyl:MaterialHatchPresetAs m (car both) (nth *qs:view* rec)))
      )
    (car h)
    ""
  )
)

;;  The Quick Shape presets read, each with its material for its view and its border (see
;;  Dyl:QuickShapeMat): ((rec . mat) ...), views the materials joined to their Cut and their
;;  Surface (see Remote>>Dyl:MaterialReadViews); a preset whose material no longer exists is
;;  left out:
(defun Dyl:QuickDrawGalleryShapes (views / res mat)
  (foreach r (Dyl:QuickShapeRead)
    (if (setq mat (assoc (nth 3 r) (if (= "Surface" (nth *qs:view* r)) (cadr views) (car views))))
      (setq res (cons (cons r (Dyl:QuickShapeMat mat r)) res))
    )
  )
  (reverse res)
)

;;  The scales of the Scale list of the gallery: those of the scale list of the drawing
;;  (ACAD_SCALELIST, in its order, without the scales of the xrefs), each (name . drawing
;;  scale), 1:50 -> ("1:50" . 50.0); the annotation scale of the drawing (CANNOSCALE) added
;;  when it is not one of them:
(defun Dyl:QuickDrawGalleryScales (/ d e res nm p u)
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
    (setq res (cons (cons nm (Remote>>Dyl:MaterialDrawScale)) res))
  )
  res
)

;;  The previews of the presets qg:all (see Dyl:QuickDrawGallerySpec) and of qg:shps (their
;;  shape, the closed outlines of its block (Dyl:QuickShapeGeomSpec), hatched with their
;;  material and outlined: a shape always has its border), (quick-draw
;;  quick-shape), made at a drawing scale other than 1 (*mt:drawscaleat*, see
;;  Remote>>Dyl:MaterialDrawScale): that of the drawing, or 2 in a drawing at 1:1. The window
;;  shows them at the scale picked in its Scale list (Scale of
;;  Installer\Windows\Engine\Gallery.cs), the hatches that keep their size on paper (scale 1
;;  in their band) as they are:
(defun Dyl:QuickDrawGallerySpecs (ds)
  ((lambda (*mt:drawscaleat*)
     (list (mapcar 'Dyl:QuickDrawGallerySpec qg:all)
           (mapcar '(lambda (x)
                      (strcat "O*" (Dyl:QuickShapeGeomSpec (nth 4 (car x))) (Remote>>Dyl:MaterialBand "P" (cdr x) 1.0))
                    )
                   qg:shps
           )
     )
   )
    (if (equal ds 1.0 1e-9) 2.0 ds)
  )
)

;;  The tile of a preset for the list of a gallery: its fields divided by tabs (see
;;  Installer\Windows\Engine\Gallery.cs):
(defun Dyl:QuickDrawGalleryTile (fields)
  (Remote>>LM:lst->str fields "\t")
)

;;  The Gallery window, only to draw (the presets are set in the Quick Draw and Quick Shape
;;  windows of the Manager), on the tab shown last (Quick Draw when a macro asks a group, or
;;  when Quick Shape is turned off). Returns what to draw: (Dyl:QuickDrawRun rec) for the
;;  Quick Draw preset whose method was clicked (or double-clicked: its default method), with
;;  that method; (Dyl:QuickShapeRun rec) for the Quick Shape preset clicked (status 6); nil
;;  when closed. Edit hatch preset, in the right-click menu of a tile (status 3 in Quick Draw,
;;  7 in Quick Shape), opens the Manager on the hatch preset of that preset
;;  (Remote>>Dyl:ManagerOn) and returns nil:
(defun Dyl:QuickDrawGallery (/ qg:all qg:grps qg:mats qg:hids qg:shps qg:sgrps qg:shids g sg mat mats views res sta
                               i m scl ds specs tab sl
                            )
  ;;  The materials read once (Remote>>Dyl:MaterialGet would read the file for each preset),
  ;;  joined to their Cut and to their Surface (each preset its view; the layers of the
  ;;  assemblies their Cut, qg:mats):
  (setq views   (Remote>>Dyl:MaterialReadViews)
        qg:mats (car views)
  )
  (foreach r (Dyl:QuickDrawRead)
    (if (setq mat (assoc (nth 3 r) (if (= "Surface" (nth *qd:view* r)) (cadr views) (car views))))
      (setq qg:all (cons (cons r (Dyl:QuickDrawMat mat r)) qg:all))
    )
  )
  (setq qg:all  (reverse qg:all)
        qg:grps (Dyl:QuickDrawGalleryGroups qg:all nil)
        g       *qd:gallerygroup*
        mats    (Remote>>Dyl:MaterialBoth)
        qg:hids (mapcar '(lambda (x) (Dyl:QuickDrawGalleryHatch (car x) mats)) qg:all)
        ;;  The Scale list, on the scale of the drawing:
        scl     (Dyl:QuickDrawGalleryScales)
        ds      (Remote>>Dyl:MaterialDrawScale)
        sl      (mapcar '(lambda (s) (Remote>>Dyl:MaterialNumP (cdr s) 8)) scl)
  )
  ;;  The Quick Shape presets, when Quick Shape is turned on (its tab shown):
  (if (Dyl:QuickDrawGalleryShapes-p)
    (setq qg:shps  (Dyl:QuickDrawGalleryShapes views)
          qg:sgrps (Dyl:QuickDrawGalleryGroups qg:shps T)
          qg:shids (mapcar '(lambda (x) (Dyl:QuickDrawGalleryShapeHatch (car x) mats)) qg:shps)
          sg       (cond ((Dyl:QuickDrawGalleryMatch (cond (*qd:galleryshapelast*) ("All")) qg:sgrps)) ("All"))
    )
  )
  (setq specs (Dyl:QuickDrawGallerySpecs ds)
        ;;  The tab: Quick Draw when a macro asks a group, else the one shown last:
        tab   (and qg:sgrps (not g) (= "QuickShape" *qd:gallerytab*))
  )
  ;;  The group asked by a macro (once), else the one shown last:
  (setq *qd:gallerygroup* nil
        g                 (cond
                            ((not g) (cond ((Dyl:QuickDrawGalleryMatch (cond (*qd:gallerylast*) ("All")) qg:grps)) ("All")))
                            ((Dyl:QuickDrawGalleryMatch g qg:grps))
                            (T (princ (strcat "\nNo Quick Draw group " g ": all the presets are shown.")) "All")
                          )
        res               (Dyl:WinShow "Dyl-QuickDrawGallery.xaml"
                                       (append (Dyl:WinList "grp" qg:grps (cond ((vl-position g qg:grps)) (0)))
                                               ;;  The order of the tiles, the one picked last (Recent first):
                                               (Dyl:WinList "srt" '("Recent" "Name" "Type") (cond (*qd:gallerysort*) (0)))
                                               (Dyl:WinList "scl" (mapcar 'car scl) (cond ((vl-position (assoc (getvar "CANNOSCALE") scl) scl)) (0)))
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
                                                                      (Dyl:QuickDrawGalleryTile
                                                                        (list (nth 2 (car x)) (nth 1 (car x)) s
                                                                              (cond ((Dyl:QuickDrawGalleryRank (car x))) (""))
                                                                              (Dyl:QuickDrawGalleryKind x)
                                                                              (Remote>>LM:lst->str (Dyl:QuickDrawGalleryMethods (car x)) ",")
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
                                                 (append (Dyl:WinList "sgrp" qg:sgrps (cond ((vl-position sg qg:sgrps)) (0)))
                                                         (list (cons "shp/scales/list" sl)
                                                               (cons "shp/list"
                                                                     (mapcar '(lambda (x h s)
                                                                                (Dyl:QuickDrawGalleryTile
                                                                                  (list (nth 2 (car x)) (nth 1 (car x)) s
                                                                                        ((lambda (qg:shape) (cond ((Dyl:QuickDrawGalleryRank (car x))) (""))) T)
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
          *qd:gallerylast* (nth (Dyl:WinIdx res "grp") qg:grps)
          *qd:gallerytab*  (if (Dyl:WinOn-p res "tqs") "QuickShape" "QuickDraw")
          *qd:gallerysort* (Dyl:WinIdx res "srt")
          i                (atoi (cond ((Dyl:WinGet res (if (member sta '(6 7)) "shp" "gal"))) ("-1")))
          m                (Dyl:WinGet res "gal.method")
    )
  )
  (if (and res qg:sgrps) (setq *qd:galleryshapelast* (nth (Dyl:WinIdx res "sgrp") qg:sgrps)))
  (cond
    ;;  Edit hatch preset: the Manager on it (modeless: the gallery ends there):
    ((and (= 3 sta) (<= 0 i) (< i (length qg:all)) (/= "" (nth i qg:hids)))
     (Remote>>Dyl:ManagerOn "HatchPresets" (nth i qg:hids))
     nil
    )
    ((and (= 7 sta) (<= 0 i) (< i (length qg:shps)) (/= "" (nth i qg:shids)))
     (Remote>>Dyl:ManagerOn "HatchPresets" (nth i qg:shids))
     nil
    )
    ;;  A Quick Shape preset clicked:
    ((and (= 6 sta) (<= 0 i) (< i (length qg:shps)))
     (list 'Dyl:QuickShapeRun (car (nth i qg:shps)))
    )
    ((and (= 1 sta) (<= 0 i) (< i (length qg:all)))
     ;;  The method picked, when the preset can be drawn with it (else its own):
     (list 'Dyl:QuickDrawRun
           (if (and m (member m (Dyl:QuickDrawGalleryMethods (car (nth i qg:all)))))
             (Remote>>Dyl:ListSubst (car (nth i qg:all)) 4 m)
             (car (nth i qg:all))
           )
     )
    )
  )
)

;;-------------------------=={ Commands }==------------------------;;

;; Quick Draw Gallery
;; Opens the gallery of the quick draw and quick shape presets, and draws the one
;; clicked.

(defun c:Dyl-QuickDrawGallery (/ run)
  (if (and (Dyl:QuickDrawGalleryNeeds) (setq run (Dyl:QuickDrawGallery))) (apply (car run) (cdr run)))
  (princ)
)

(princ)
