;; Dyl-LayerKey - Dynalisp layer keys: named keys mapped to a layer and its properties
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

;;  Loaded at startup with the other Remote files, before the Apps.
;;
;;  A layer key is a short name (e.g. "THIN") used by the Apps instead of a layer
;;  name, like the AutoCAD Architecture layer keys but in plain AutoCAD. Each key
;;  gives the layer to use, and the properties to create it with when the drawing
;;  does not have it. An existing layer whose properties differ from those of its key is
;;  updated only when the user says so (asked once per drawing and session, or the answer
;;  remembered, see Remote>>Dyl:LayerKeyCheck).
;;
;;  The keys are saved to Modules\Dynalisp\Res\LayerKeys.csv and edited with the Layer Keys
;;  window (Remote>>Dyl:LayerKeyDialog, command Dyl-LayerKeys). Default keys can be
;;  edited and reset, not renamed or deleted; custom keys can be added freely.
;;
;;  A key is a list of strings:
;;  (key layer color linetype lineweight plot description aec keepcolor)
;;  color: ACI 1-255, lineweight: "Default" or millimetres ("0.25"), plot, aec and keepcolor:
;;  "1" or "0". keepcolor "1": its layer keeps the color of the key in every phase (see
;;  Remote>>Dyl:LayerKeyKeepColor), else a phase gives it its phase color.
;;  (LayerKeys.csv of older versions had a Phased column before Aec: it is ignored, see
;;  Remote>>Dyl:LayerKeyFix.)
;;
;;  aec "1": an AEC layer override, a default key of the AutoCAD Architecture layer keys
;;  (*lk:aec*, e.g. DOOR), with the layer and the properties the AIA (256 Color) layer key
;;  style gives it (DOOR -> A-Door, color 31, 0.25 mm). Only its key is locked (as any
;;  default key): the rest is edited as for the other keys. As shipped (its default values),
;;  with AutoCAD Architecture, its layer is the one the layer key style of the drawing gives
;;  it (AECREMAPLAYERS, see Remote>>Dyl:LayerKeyAecLayer); without it, when the style has no
;;  such key, or once edited, its own layer, created with its values.
;;
;;  Every key is phased: while auto-phase is on, a key gives its layer in the active phase of
;;  the drawing (see Dyl-LayerPhase.lsp): THIN -> A-Detl-Thin-E in existing, A-Detl-Thin when
;;  auto-phase is off or the drawing has no active phase. A phase layer is created with the
;;  phase color (existing 20#, demolished 2#), or with the color of its key when the key keeps
;;  its color (keepcolor). Auto-phase also moves the objects
;;  created on the layer of a key to the active phase.
;;
;;  Use in an App:
;;    (Remote>>Dyl:LayerKeyLayer "THIN")         -> layer name, created if missing
;;    (Remote>>Dyl:LayerKeyApply (entlast) "THIN") -> puts an object on that layer


;;  Default keys, restored by the Reset key and Restore defaults buttons:
(setq *lk:defaults* '(("FINE" "A-Detl-Fine" "1" "CONTINUOUS" "0.18" "1" "Detail: Fine Lines" "0" "0")
                      ("THIN" "A-Detl-Thin" "2" "CONTINUOUS" "0.25" "1" "Detail: Thin Lines" "0" "0")
                      ("MED" "A-Detl-Medm" "3" "CONTINUOUS" "0.35" "1" "Detail: Medium Lines" "0" "0")
                      ("WIDE" "A-Detl-Wide" "4" "CONTINUOUS" "0.50" "1" "Detail: Wide Lines" "0" "0")
                      ("XLINE" "A-Detl-XFin" "8" "CONTINUOUS" "0.13" "1" "Detail: Extra Fine Lines" "0" "0")
                      ("HATCH" "A-Detl-Patt" "8" "CONTINUOUS" "0.18" "1" "Detail: Texture Or Hatch Patterns" "0" "0")
                      ("G-DS-ANNO-STD-BACKGROUND_SCREEN" "A-Detl-Scrn" "254" "CONTINUOUS" "0.18" "1"
                       "Detail: Screening Of Coordination Objects And Backgrounds" "0" "0"
                      )
                      ;;  The outlines of the regions of a material without hatch (see
                      ;;  *mt:regionkey* in Dyl-Materials.lsp), not plotted:
                      ("MATREGION" "A-Detl-Matl-Nplt" "8" "CONTINUOUS" "0.18" "0" "Detail: Material Regions Without Hatch" "0" "0")
                      ;;  The simulation zones and the climate zones of the 2D details (see
                      ;;  *sim:zonekey* in Apps\Analysis\Dyl-Simulation.lsp), not plotted:
                      ("SIMZONE" "G-Anno-Simu-Nplt" "30" "DASHED" "0.18" "0" "Simulation: Simulation Zones" "0" "0")
                      ("SIMCLIMATE" "G-Anno-Clim-Nplt" "151" "CONTINUOUS" "0.18" "0" "Simulation: Climate Zones" "0" "0")
                      ;;  What is kept of a simulation (see *sim:keepkeys*), plotted:
                      ("SIMISOTHERM" "A-Detl-Isot" "150" "CONTINUOUS" "0.18" "1" "Simulation: Isotherms" "0" "0")
                      ("SIMDEWPOINT" "A-Detl-Dewp" "6" "CONTINUOUS" "0.35" "1" "Simulation: Dew Point Line" "0" "0")
                      ("SIMCONDENSATION" "A-Detl-Cond" "6" "CONTINUOUS" "0.18" "1" "Simulation: Condensation" "0" "0")
                     )
      ;;  Module Res folder (this file loads before Dyl-Paths.lsp sets *dyl:dylres):
      *lk:file*     (strcat (if *dyl:dylres *dyl:dylres (strcat *dyl:dyl "\\Res")) "\\LayerKeys.csv")
      *lk:header*   '("Key" "Layer" "Color" "Linetype" "Lineweight" "Plot" "Description" "Aec" "KeepColor")
      *lk:weights*  '("Default" "0.00" "0.05" "0.09" "0.13" "0.15" "0.18" "0.20" "0.25" "0.30" "0.35" "0.40"
                      "0.50" "0.53" "0.60" "0.70" "0.80" "0.90" "1.00" "1.06" "1.20" "1.40" "1.58" "2.00" "2.11"
                     )
)

;;  AEC layer overrides: the keys of the AutoCAD Architecture layer key styles (key layer
;;  color linetype lineweight plot description), default keys (see above). Their layer and properties are those of the AIA (256 Color) layer
;;  key style (AecLayerStd.dwg of AutoCAD Architecture 2027, read with AECREMAPLAYERS);
;;  MASS ELEM is not in that style: its layer is named after it. The keys of the details (FINE, THIN, MED, WIDE, XLINE, HATCH) stay the
;;  DynALisp keys above:
(setq *lk:aec* '(("ANNDTOBJ" "G-Detl-Iden" "31" "CONTINUOUS" "0.25" "1" "Detail marks")
                  ("ANNELKEY" "G-Elev-Iden" "151" "CONTINUOUS" "0.25" "1" "Elevation marks")
                  ("ANNELOBJ" "G-Elev-Line" "141" "CONTINUOUS" "0.25" "0" "Elevation Definition Lines")
                  ("ANNMASK" "G-Anno-Mask" "170" "CONTINUOUS" "0.18" "1" "Aec Masking Objects")
                  ("ANNMATCH" "G-Anno-Matc" "214" "CONTINUOUS" "0.70" "1" "Match Lines")
                  ("ANNOBJ" "G-Anno-Note" "231" "CONTINUOUS" "0.25" "1" "Notes, leaders, etc.")
                  ("ANNREV" "G-Anno-Revs" "71" "CONTINUOUS" "0.25" "1" "Revisions")
                  ("ANNSXKEY" "G-Sect-Iden" "191" "CONTINUOUS" "0.25" "1" "Section marks")
                  ("ANNSXOBJ" "G-Sect-Line" "181" "CONTINUOUS" "0.18" "0" "Section lines")
                  ("ANNSYMOBJ" "G-Anno-Symb" "131" "CONTINUOUS" "0.25" "1" "Annotation marks")
                  ("APPL" "A-Appl" "11" "CONTINUOUS" "0.25" "1" "Appliances")
                  ("CASE" "A-Case" "31" "CONTINUOUS" "0.25" "1" "Casework")
                  ("CASENO" "A-Case-Iden" "31" "CONTINUOUS" "0.25" "1" "Casework tags")
                  ("CEILGRID" "A-Clng-Grid" "72" "CONTINUOUS" "0.50" "1" "Ceiling grids")
                  ("CEILOBJ" "A-Clng" "13" "CONTINUOUS" "0.50" "1" "Ceiling objects")
                  ("CHASE" "A-Wall-Chas" "91" "CONTINUOUS" "0.25" "1" "Chases")
                  ("COGO" "AS-Ctrl" "7" "CONTINUOUS" "0.18" "1" "Control Points")
                  ("COLUMN" "S-Cols" "112" "CONTINUOUS" "0.50" "1" "Columns")
                  ("COMMUN" "T-Comm" "130" "CONTINUOUS" "0.18" "1" "Communication")
                  ("CONTROL" "T-Ctrl" "230" "CONTINUOUS" "0.18" "1" "Control systems")
                  ("CWLAYOUT" "A-Glaz-Curt" "52" "CONTINUOUS" "0.50" "1" "Curtain Walls")
                  ("CWUNIT" "A-Glaz-Curt-Unit" "51" "CONTINUOUS" "0.25" "1" "Curtain Wall Units")
                  ("DIMLINE" "G-Anno-Dims" "211" "CONTINUOUS" "0.25" "1" "Dimensions")
                  ("DIMMAN" "G-Anno-Dims" "211" "CONTINUOUS" "0.25" "1" "Dimensions (AutoCAD points)")
                  ("DISPTHEME" "G-Anno-Them" "52" "CONTINUOUS" "0.50" "1" "Display Theme Legends")
                  ("DOOR" "A-Door" "31" "CONTINUOUS" "0.25" "1" "Doors")
                  ("DOORNO" "A-Door-Iden" "31" "CONTINUOUS" "0.25" "1" "Door tags")
                  ("DRAINAGE" "P-Pipe-Dran" "150" "CONTINUOUS" "0.18" "1" "Drainage")
                  ("ELEC" "E-Elec" "71" "CONTINUOUS" "0.25" "1" "Electrical")
                  ("ELECNO" "E-Elec-Iden" "31" "CONTINUOUS" "0.25" "1" "Electrical tags")
                  ("ELEV" "G-Elev" "111" "CONTINUOUS" "0.50" "1" "Elevations")
                  ("ELEVAT" "A-Evtr" "172" "CONTINUOUS" "0.35" "1" "Elevators")
                  ("ELEVHIDE" "G-Elev" "111" "CONTINUOUS" "0.50" "1" "Elevations (2D)")
                  ("EQUIP" "G-Eqpm" "71" "CONTINUOUS" "0.25" "1" "Equipment")
                  ("EQUIPNO" "G-Eqpm-Iden" "31" "CONTINUOUS" "0.25" "1" "Equipment tags")
                  ("FINCEIL" "A-Clng-Iden" "31" "CONTINUOUS" "0.25" "1" "Ceiling tags")
                  ("FINFLOOR" "A-Flor-Iden" "31" "CONTINUOUS" "0.25" "1" "Finish tags")
                  ("FIRE" "F-Eqpm" "91" "CONTINUOUS" "0.25" "1" "Fire system equip.")
                  ("FURN" "I-Furn" "30" "CONTINUOUS" "0.18" "1" "Furniture")
                  ("FURNNO" "I-Furn-Iden" "31" "CONTINUOUS" "0.25" "1" "Furniture tags")
                  ("G-DS-ANNO-STD-NON_PLOTTABLE_OBJECTS" "G-Anno-Stnd-Nplt" "140" "CONTINUOUS" "0.18" "0" "General Annotation Layer Key: Non-Plottable Objects")
                  ("G-DS-ANNO-STD-NON_PLOTTABLE_OBJECTS_SCREEN" "G-Anno-Stnd-Nplt-Scrn" "8" "CONTINUOUS" "0.18" "0" "General Annotation Layer Key: Non-Plottable Screened Objects")
                  ("GRIDBUB" "S-Grid-Iden" "31" "CENTER" "0.25" "1" "Plan grid bubbles")
                  ("GRIDLINE" "S-Grid" "191" "CENTER" "0.25" "1" "Column Grids")
                  ("HIDDEN" "G-Detl-Hidd" "1" "HIDDEN2" "0.18" "1" "Hidden lines")
                  ("LAYGRID" "G-Grid-Nplt" "200" "DASHED" "0.18" "0" "Layout grids")
                  ("LIGHTCLG" "E-Lite-Clng" "193" "CONTINUOUS" "0.50" "1" "Ceiling lighting")
                  ("LIGHTW" "E-Lite-Wall" "53" "CONTINUOUS" "0.50" "1" "Wall lighting")
                  ("MASS ELEM" "MASS ELEM" "7" "CONTINUOUS" "Default" "1" "Massing elements")
                  ("MASSGRPS" "G-Mass-Grps" "13" "CONTINUOUS" "0.50" "1" "Massing groups")
                  ("MASSSLCE" "G-Mass-Slce" "51" "DASHED" "0.25" "1" "Massing Slices")
                  ("OPENING" "A-Wall-Open" "31" "CONTINUOUS" "0.25" "1" "Wall openings")
                  ("PEOPLE" "A-Elev-Pepl" "30" "CONTINUOUS" "0.18" "1" "People")
                  ("PFIXT" "P-Fixt" "131" "CONTINUOUS" "0.25" "1" "Plumbing fixtures")
                  ("PLANTS" "L-Site-Plnt" "71" "CONTINUOUS" "0.25" "1" "Plants - outdoor")
                  ("PLANTSI" "I-Furn-Plnt" "70" "CONTINUOUS" "0.18" "1" "Plants - indoor")
                  ("POLYGON" "G-Poly" "110" "CONTINUOUS" "0.50" "1" "AEC Polygons")
                  ("POWER" "E-Wire-Powr" "113" "CONTINUOUS" "0.50" "1" "Electrical power")
                  ("PRCL" "AS-Prop" "7" "CONTINUOUS" "0.18" "1" "Property")
                  ("PRK-SYM" "C-Site-Prkg" "70" "CONTINUOUS" "0.18" "1" "Parking symbols")
                  ("RBFINISHID" "G-Spce-Stnd-Iden" "31" "CONTINUOUS" "0.25" "1" "Room Book Layer Key: Finish ID's")
                  ("RBQUANTITYID" "G-Spce-Stnd-Iden" "31" "CONTINUOUS" "0.25" "1" "Room Book Layer Key: Quantity ID's")
                  ("ROOF" "A-Roof" "132" "CONTINUOUS" "0.35" "1" "Rooflines")
                  ("ROOFSLAB" "A-Roof-Slab" "12" "CONTINUOUS" "0.35" "1" "Roof Slabs")
                  ("ROOMNO" "A-Area-Room-Iden" "31" "CONTINUOUS" "0.25" "1" "Room tags")
                  ("SCHEDOBJ" "G-Schd" "231" "CONTINUOUS" "0.25" "1" "Schedule tables")
                  ("SEATNO" "I-Furn-Iden" "31" "CONTINUOUS" "0.25" "1" "Seating tags")
                  ("SECT" "G-Sect" "73" "CONTINUOUS" "0.50" "1" "Miscellaneous sections")
                  ("SECTHIDE" "G-Sect" "73" "CONTINUOUS" "0.50" "1" "Sections (2D)")
                  ("SITE" "C-Site" "91" "CONTINUOUS" "0.25" "1" "Site")
                  ("SLAB" "A-Slab" "192" "CONTINUOUS" "0.35" "1" "Slabs")
                  ("SPACENO" "G-Area-Spce-Iden" "31" "CONTINUOUS" "0.25" "1" "Space numbers")
                  ("SPACEOBJ" "G-Area-Spce" "52" "CONTINUOUS" "0.50" "1" "Spaces")
                  ("STAIR" "A-Flor-Strs" "31" "CONTINUOUS" "0.25" "1" "Stairs")
                  ("STAIRH" "A-Flor-Strs-Hral" "11" "CONTINUOUS" "0.25" "1" "Stair handrails")
                  ("STRUCTBEAM" "S-Beam" "72" "CONTINUOUS" "0.50" "1" "Structural Beams")
                  ("STRUCTBEAMIDEN" "S-Beam-Iden" "31" "CONTINUOUS" "0.25" "1" "Structural Beam Tags")
                  ("STRUCTBRACE" "S-Cols-Brcg" "92" "DASHED" "0.35" "1" "Structural Braces")
                  ("STRUCTBRACEIDEN" "S-Cols-Brcg-Iden" "31" "CONTINUOUS" "0.25" "1" "Structural Brace Tags")
                  ("STRUCTCOLS" "S-Cols" "112" "CONTINUOUS" "0.50" "1" "Structural Columns")
                  ("STRUCTCOLSIDEN" "S-Cols-Iden" "31" "CONTINUOUS" "0.25" "1" "Structural Column Tags")
                  ("SWITCH" "E-Devc-Swch" "11" "CONTINUOUS" "0.25" "1" "Electrical switches")
                  ("TINN" "AS-Tinn" "7" "CONTINUOUS" "0.18" "1" "Triangulated irregular network")
                  ("TITSCALE" "G-Anno-Titl-Scal" "231" "CONTINUOUS" "0.25" "1" "Graphical Scales")
                  ("TITTEXT" "G-Anno-Ttlb" "213" "CONTINUOUS" "0.50" "1" "Border and title block")
                  ("TITTEXT-DWG" "G-Anno-Titl-Text" "233" "CONTINUOUS" "0.50" "1" "Drawing title text")
                  ("TOILACC" "P-Flor-Spcl" "90" "CONTINUOUS" "0.18" "1" "Arch. specialties")
                  ("TOILNO" "P-Flor-Fixt-Iden" "31" "CONTINUOUS" "0.25" "1" "Toilet tags")
                  ("TOPO" "AS-Topo" "7" "CONTINUOUS" "0.18" "1" "Topography")
                  ("UTIL" "C-Site-Util" "91" "CONTINUOUS" "0.25" "1" "Site utilities")
                  ("VEHICLES" "C-Site-Vhcl" "30" "CONTINUOUS" "0.18" "1" "Vehicles")
                  ("VIEWPORT" "G-View-Nplt" "140" "CONTINUOUS" "0.18" "0" "Sheet View viewports")
                  ("WALL" "A-Wall" "113" "CONTINUOUS" "0.50" "1" "Walls")
                  ("WALLFIRE" "F-Wall-Fire-Patt" "152" "DASHED" "0.35" "1" "Fire wall patterning")
                  ("WALLNO" "A-Anno-Wall-Iden" "31" "CONTINUOUS" "0.25" "1" "Wall tags")
                  ("WIND" "A-Glaz" "51" "CONTINUOUS" "0.25" "1" "Windows")
                  ("WINDASSEM" "A-Glaz-Assm" "71" "CONTINUOUS" "0.25" "1" "Window Assemblies")
                  ("WINDNO" "A-Glaz-Iden" "31" "CONTINUOUS" "0.25" "1" "Window tags")
                  ("ZONE" "G-Area-Zone" "52" "CONTINUOUS" "0.50" "1" "Zones")
                  ("ZONENO" "G-Area-Zone-Iden" "31" "CONTINUOUS" "0.25" "1" "Zone tags")
                 )
)
;;  Keys no longer used: dropped when LayerKeys.csv is read (see Remote>>Dyl:LayerKeyFix):
(setq *lk:removed* '("G_DS_ANNO_STD_ANNOTATION_SCREEN"))

;;  Keys kept for compatibility only (the display configurations of AutoCAD Architecture),
;;  never given to a material: out of the layer key popups of the Materials window, refused
;;  by a double-click in the Layer Keys window opened from it, and replaced by HATCH in a
;;  material that has one (see Remote>>Dyl:MaterialFix):
(setq *lk:nomaterial* "G-DS-ANNO-STD-*")

;;  T when the key can be given to a material (see *lk:nomaterial*):
(defun Remote>>Dyl:LayerKeyMaterial-p (key)
  (not (wcmatch (strcase key) *lk:nomaterial*))
)

(setq *lk:defaults*
       (append *lk:defaults*
               (mapcar '(lambda (x) (append x '("1" "0"))) *lk:aec*)
       )
)

;;-------------------------=={ Keys }==------------------------;;

;;  Lineweight cell -> item of *lk:weights* ("Default" when it is not a valid lineweight):
(defun Remote>>Dyl:LayerKeyWeight (str / mm)
  (cond
    ((not (setq mm (distof str 2))) "Default")
    ((vl-some '(lambda (w) (if (equal mm (distof w 2) 1e-6) w)) (cdr *lk:weights*)))
    ("Default")
  )
)

;;  Clean a row read from LayerKeys.csv, returns nil when the key or the layer is not valid,
;;  or when the key is no longer used (*lk:removed*):
(defun Remote>>Dyl:LayerKeyFix (row / aci)
  (setq aci (atoi (nth 2 row)))
  (if (and (/= "" (car row))
           (snvalid (car row))
           (/= "" (nth 1 row))
           (snvalid (nth 1 row))
           (not (member (strcase (car row)) *lk:removed*))
      )
    (list (strcase (car row))
          (nth 1 row)
          (itoa (if (<= 1 aci 255) aci 7))
          (if (= "" (nth 3 row)) "CONTINUOUS" (strcase (nth 3 row)))
          (Remote>>Dyl:LayerKeyWeight (nth 4 row))
          (if (= "0" (nth 5 row)) "0" "1")
          (nth 6 row)
          (if (assoc (strcase (car row)) *lk:aec*) "1" "0")
          (if (= "1" (nth 8 row)) "1" "0")
    )
  )
)

;;  Read LayerKeys.csv. Default keys missing from the file are added with their default values.
;;  The keys read are kept (*lk:readcache*: (stamp . keys)) and given again while the file has
;;  the same date and size: every App, the reactors of the objects added at the end of each
;;  command and Remote>>Dyl:LayerKeyGet (one key) read the whole file each time:
(defun Remote>>Dyl:LayerKeyRead (/ fle stm row lst miss)
  (setq fle (Dyl:UserFile *lk:file*)
        stm (list fle (vl-file-systime fle) (vl-file-size fle))
  )
  (if (and *lk:readcache* (equal stm (car *lk:readcache*)))
    (cdr *lk:readcache*)
    (progn
      (foreach x (Remote>>Dyl:CsvRead fle 9)
        (if (and (setq row (Remote>>Dyl:LayerKeyFix x)) (not (assoc (car row) lst)))
          (setq lst (cons row lst))
        )
      )
      (setq lst (reverse lst))
      (foreach x *lk:defaults*
        (if (not (assoc (car x) lst)) (setq miss (cons x miss)))
      )
      (setq lst            (append lst (reverse miss))
            *lk:readcache* (cons stm lst)
      )
      lst
    )
  )
)

;;  The keys read (Remote>>Dyl:LayerKeyRead), read again when DynALisp loads:
(setq *lk:readcache* nil)

;;  Write LayerKeys.csv (its user copy), returns T on success (nil if the file is open in Excel).
;;  The keys kept are dropped, even when the date of the file did not change:
(defun Remote>>Dyl:LayerKeyWrite (lst)
  (setq *lk:readcache* nil)
  (Remote>>Dyl:CsvWrite (cons *lk:header* lst) (Dyl:UserFileW *lk:file*))
)

;;  T when the key rec is an AEC layer override (see above):
(defun Remote>>Dyl:LayerKeyAec-p (rec)
  (= "1" (nth 7 rec))
)

;;  Layer the layer key style of the drawing gives the AEC key key, with AutoCAD Architecture
;;  (command AECREMAPLAYERS: a temporary point remapped to the key, its layer read, then
;;  erased; the command creates the layer when the drawing does not have it). nil without
;;  AutoCAD Architecture, while a command or a dialog is active (no command can run then),
;;  or when the style has no such key (the point stays on layer 0):
(defun Remote>>Dyl:LayerKeyAecLayer (key / e lay cmd)
  ;;  Not while *lk:noask* is set (no command can run then):
  (if (and (not *lk:noask*)
           (getcname "_AECREMAPLAYERS")
           (= 0 (logand 11 (getvar "CMDACTIVE")))
           (setq e (entmakex (list '(0 . "POINT") '(8 . "0") '(10 0.0 0.0 0.0))))
      )
    (progn
      (setq cmd (getvar "CMDECHO"))
      (setvar "CMDECHO" 0)
      (vl-catch-all-apply 'vl-cmdf (list "_.AECREMAPLAYERS" e "" key))
      ;;  A key the style does not have is asked again: the command is cancelled:
      (repeat 3 (if (< 0 (logand 3 (getvar "CMDACTIVE"))) (command)))
      (setvar "CMDECHO" cmd)
      (setq lay (cdr (assoc 8 (entget e))))
      (entdel e)
      (if (and lay (/= "0" lay)) lay)
    )
  )
)

;;  Return the definition of a key, or nil when it is not defined:
(defun Remote>>Dyl:LayerKeyGet (key)
  (assoc (strcase key) (Remote>>Dyl:LayerKeyRead))
)

;;  Lineweight of a key (rec) as AutoCAD stores it: hundredths of mm, -3 for Default:
(defun Remote>>Dyl:LayerKeyLw (rec)
  (if (= "Default" (nth 4 rec)) -3 (fix (+ 0.5 (* 100 (distof (nth 4 rec) 2)))))
)

;;  Give the layer lay (a vla object) the color, linetype, lineweight and plot of the key
;;  definition rec (the linetype is loaded from acad.lin / acadiso.lin when needed, the
;;  linetype of the layer is kept when it cannot be loaded):
(defun Remote>>Dyl:LayerKeyProps (lay rec / doc lin)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object))
        lin (findfile (if (= 1 (getvar "MEASUREMENT")) "acadiso.lin" "acad.lin"))
  )
  (if (and lin (not (tblsearch "LTYPE" (nth 3 rec))))
    (vl-catch-all-apply 'vla-Load (list (vla-get-Linetypes doc) (nth 3 rec) lin))
  )
  (vla-put-Color lay (atoi (nth 2 rec)))
  (if (tblsearch "LTYPE" (nth 3 rec)) (vla-put-Linetype lay (nth 3 rec)))
  (vla-put-Lineweight lay (Remote>>Dyl:LayerKeyLw rec))
  (vla-put-Plottable lay (if (= "1" (nth 5 rec)) :vlax-true :vlax-false))
)

;;  Create the layer of a key definition with its properties (see Remote>>Dyl:LayerKeyProps)
;;  and its description:
(defun Remote>>Dyl:LayerKeyMake (rec / lay)
  (if
    (not
      (vl-catch-all-error-p
        (setq lay (vl-catch-all-apply
                    'vla-Add
                    (list (vla-get-Layers (vla-get-ActiveDocument (vlax-get-acad-object))) (nth 1 rec))
                  )
        )
      )
    )
    (progn
      (Remote>>Dyl:LayerKeyProps lay rec)
      (vla-put-Description lay (nth 6 rec))
      (princ (strcat "\nLayer created: " (nth 1 rec) " (layer key " (car rec) ")"))
    )
  )
)

;;-------------------------=={ Layers that differ from their key }==------------------------;;

;;  A layer of a key that exists in the drawing with other properties (color, linetype,
;;  lineweight, plot; the description is not compared) is checked the first time the key
;;  gives it in the drawing with those values (once per session and values, *lk:checked*: the
;;  layers checked with the values they were checked against, a global of the drawing, see
;;  Remote>>Dyl:LayerKeyChecked; a key edited is checked again, and OK in the Layer Keys window
;;  forgets them all). The user is asked whether to update it to its key (Yes / No), unless the
;;  answer was remembered ("Remember my answer", the Layer keys section of Dyl-Settings):
;;  DynalispLayerKeyUpdate "1", updated without asking; DynalispLayerKeyKeep "1", kept
;;  without asking (one of them at most, both off on a new installation: asked).

;;  The remembered answer: "Update", "Keep", nil (asked):
(defun Remote>>Dyl:LayerKeyMatch ()
  (cond
    ((= "1" (getenv "DynalispLayerKeyUpdate")) "Update")
    ((= "1" (getenv "DynalispLayerKeyKeep")) "Keep")
  )
)

;;  Remember the answer m ("Update", "Keep"; nil: ask again):
(defun Remote>>Dyl:LayerKeyMatchSet (m)
  (setenv "DynalispLayerKeyUpdate" (if (= "Update" m) "1" "0"))
  (setenv "DynalispLayerKeyKeep" (if (= "Keep" m) "1" "0"))
)

;;  Lineweight as text (hundredths of mm, -3 Default, -1 / -2 ByLayer / ByBlock):
(defun Remote>>Dyl:LayerKeyLwText (lw)
  (cond
    ((= -3 lw) "Default")
    ((< lw 0) "By layer")
    ((strcat (rtos (/ lw 100.0) 2 2) " mm"))
  )
)

;;  The properties of the layer of rec (its layer in the drawing, see
;;  Remote>>Dyl:LayerKeyInDrawing) that differ from rec: ("Color: 5 (layer key: 2)" ...), nil
;;  when they are the same or the layer is missing:
(defun Remote>>Dyl:LayerKeyDiffs (rec / e ed c lt lw pl res)
  (if (setq e (tblobjname "LAYER" (nth 1 rec)))
    (progn
      (setq ed (entget e)
            c  (abs (cdr (assoc 62 ed)))
            lt (cond ((cdr (assoc 6 ed))) ("CONTINUOUS"))
            lw (cond ((cdr (assoc 370 ed))) (-3))
            pl (if (= 0 (cdr (assoc 290 ed))) "0" "1")
      )
      (if (or (assoc 420 ed) (/= c (atoi (nth 2 rec))))
        (setq res (cons (strcat "Color: " (if (assoc 420 ed) "a true color" (itoa c)) " (layer key: " (nth 2 rec) ")") res))
      )
      (if (/= (strcase lt) (strcase (nth 3 rec)))
        (setq res (cons (strcat "Linetype: " lt " (layer key: " (nth 3 rec) ")") res))
      )
      (if (/= lw (Remote>>Dyl:LayerKeyLw rec))
        (setq res (cons (strcat "Lineweight: " (Remote>>Dyl:LayerKeyLwText lw) " (layer key: "
                                (Remote>>Dyl:LayerKeyLwText (Remote>>Dyl:LayerKeyLw rec)) ")"
                        )
                        res
                  )
        )
      )
      (if (/= pl (nth 5 rec))
        (setq res (cons (strcat "Plot: " (if (= "1" pl) "Yes" "No") " (layer key: " (if (= "1" (nth 5 rec)) "Yes" "No") ")") res))
      )
      (reverse res)
    )
  )
)

;;  Update the layer of rec to its properties (see Remote>>Dyl:LayerKeyProps):
(defun Remote>>Dyl:LayerKeyUpdate (rec / lay)
  (if (not (vl-catch-all-error-p
             (setq lay (vl-catch-all-apply
                         'vla-Item
                         (list (vla-get-Layers (vla-get-ActiveDocument (vlax-get-acad-object))) (nth 1 rec))
                       )
             )
           )
      )
    (if (vl-catch-all-error-p (vl-catch-all-apply 'Remote>>Dyl:LayerKeyProps (list lay rec)))
      (princ (strcat "\n--> The layer " (nth 1 rec) " could not be updated to its layer key " (car rec) "."))
      (princ (strcat "\nLayer updated to its layer key " (car rec) ": " (nth 1 rec) "."))
    )
  )
)

;;  Ask whether to update the layer of rec, whose properties dif differ from it (see
;;  Remote>>Dyl:LayerKeyDiffs), in Res\Dyl-LayerKeyAsk.xaml: Yes / No, Remember my answer (the
;;  answer then remembered, see Remote>>Dyl:LayerKeyMatchSet); on the command line without
;;  the windows of DynALisp. Returns T on Yes:
(defun Remote>>Dyl:LayerKeyAsk (rec dif / res sta)
  (setq res (Dyl:WinShow "Dyl-LayerKeyAsk.xaml"
                         (list (cons "msg"
                                     (Remote>>LM:lst->str
                                       (cons (strcat "The layer " (nth 1 rec) " differs from its layer key " (car rec) ":")
                                             (mapcar '(lambda (d) (strcat "    " d)) dif)
                                       )
                                       "\n"
                                     )
                               )
                               (cons "rem" "0")
                         )
            )
        sta (car res)
  )
  (cond
    ((not res)
     (initget "Yes No")
     (setq sta (if (= "No" (getkword (strcat "\nUpdate the layer " (nth 1 rec) " to the values of its layer key "
                                             (car rec) "? [Yes/No] <Yes>: "
                                     )
                           )
                   )
                 0
                 1
               )
     )
    )
    ((= "1" (cdr (assoc "rem" (cdr res))))
     (Remote>>Dyl:LayerKeyMatchSet (if (= 1 sta) "Update" "Keep"))
     (princ (strcat "\nAnswer remembered: the layers that differ from their layer key are "
                    (if (= 1 sta) "updated" "kept")
                    " without asking (Dyl-Settings, Layer keys)."
            )
     )
    )
  )
  (= 1 sta)
)

;;  Check the layer of rec (its layer in the drawing) against rec, once per session: when it
;;  differs, it is updated or kept as remembered, else the user is asked (only while no
;;  command runs: else asked the next time the key is used):
;;  What *lk:checked* keeps of the layer of rec: its name and the values it is checked against
;;  (a key edited since, e.g. Keep this color in every phase checked, gives other values: the
;;  layer is checked again):
(defun Remote>>Dyl:LayerKeyChecked (rec)
  (list (strcase (nth 1 rec)) (nth 2 rec) (strcase (nth 3 rec)) (nth 4 rec) (nth 5 rec))
)

(defun Agl:LayerKeyCheck (rec / nam dif m)
  (setq nam (Remote>>Dyl:LayerKeyChecked rec))
  (cond
    ((member nam *lk:checked*))
    ((not (setq dif (Remote>>Dyl:LayerKeyDiffs rec))) (setq *lk:checked* (cons nam *lk:checked*)))
    ((= "Keep" (setq m (Remote>>Dyl:LayerKeyMatch))) (setq *lk:checked* (cons nam *lk:checked*)))
    ((= "Update" m)
     (setq *lk:checked* (cons nam *lk:checked*))
     (Remote>>Dyl:LayerKeyUpdate rec)
    )
    ;;  Not from a reactor (*lk:noask*: no window there):
    ((and (= 0 (logand 15 (getvar "CMDACTIVE"))) (not *lk:noask*))
     (setq *lk:checked* (cons nam *lk:checked*))
     (if (Remote>>Dyl:LayerKeyAsk rec dif) (Remote>>Dyl:LayerKeyUpdate rec))
    )
  )
)
(setq Remote>>Dyl:LayerKeyCheck Agl:LayerKeyCheck)  ; former name, for the host until step 4 of the split

;;  Color the layer lay (its name without phase) keeps in every phase: the color of the key
;;  whose layer it is when that key keeps its color (keepcolor), nil otherwise (the phase
;;  gives the color, see Remote>>Dyl:PhaseMake):
(defun Remote>>Dyl:LayerKeyKeepColor (lay)
  (vl-some '(lambda (r) (if (and (= "1" (nth 8 r)) (= (strcase lay) (strcase (nth 1 r)))) (atoi (nth 2 r))))
           (Remote>>Dyl:LayerKeyRead)
  )
)

;;  The layer key whose layer is base (a layer name without its phase), nil when none:
(defun Remote>>Dyl:LayerKeyOfLayer (base)
  (vl-some '(lambda (r) (if (= (strcase base) (strcase (nth 1 r))) r)) (Remote>>Dyl:LayerKeyRead))
)

;;  What the layer lay should be when it is the layer of a key (base, its name without phase)
;;  in the phase code (nil: unphased): the key definition with the name lay and the color of
;;  that phase (the color of the key when it keeps it, or unphased); nil when base is not the
;;  layer of a key. To check a layer an App did not get from its key (Dyl-LayerTransfer, see
;;  Remote>>Dyl:LayerKeyCheck):
(defun Agl:LayerKeyExpected (lay base code / rec)
  (if (setq rec (Remote>>Dyl:LayerKeyOfLayer base))
    (Remote>>Dyl:ListSubst
      (Remote>>Dyl:ListSubst rec 1 lay)
      2
      (if (or (= "1" (nth 8 rec)) (not code)) (nth 2 rec) (itoa (Remote>>Dyl:PhaseColor (atoi (nth 2 rec)) nil code)))
    )
  )
)
(setq Remote>>Dyl:LayerKeyExpected Agl:LayerKeyExpected)  ; former name, for the host until step 4 of the split

;;  The key definition rec as its layer is in this drawing:the layer in the active phase
;;  while auto-phase is on, with the color of that phase (the color of the key when it keeps
;;  it):
(defun Remote>>Dyl:LayerKeyInDrawing (rec / lay)
  (if (/= (setq lay (Remote>>Dyl:LayerKeyName rec)) (nth 1 rec))
    (Remote>>Dyl:ListSubst
      (Remote>>Dyl:ListSubst rec 1 lay)
      2
      (if (= "1" (nth 8 rec)) (nth 2 rec) (itoa (Remote>>Dyl:PhaseColor (atoi (nth 2 rec)) nil (Remote>>Dyl:PhaseGet))))
    )
    rec
  )
)

;;  Layer name of a key definition: its layer, followed by the active phase while auto-phase
;;  is on (A-Detl-Thin-E):
(defun Remote>>Dyl:LayerKeyName (rec / pha)
  (if (and (Remote>>Dyl:PhaseAuto-p) (setq pha (Remote>>Dyl:PhaseGet)))
    (strcat (nth 1 rec) "-" pha)
    (nth 1 rec)
  )
)

;;  Layer lay in the active phase while auto-phase is on, created from lay (with the phase
;;  color) when missing; else lay:
(defun Remote>>Dyl:LayerKeyInPhase (lay / pha new)
  (if (and (Remote>>Dyl:PhaseAuto-p)
           (setq pha (Remote>>Dyl:PhaseGet))
           (Remote>>Dyl:PhaseMake lay (setq new (strcat lay "-" pha)) nil pha)
      )
    new
    lay
  )
)

;;  Layers of the keys (all phased), upper case (auto-phase adds the active phase to them):
(defun Remote>>Dyl:LayerKeyPhased ()
  (mapcar '(lambda (r) (strcase (nth 1 r))) (Remote>>Dyl:LayerKeyRead))
)

;;  Thaw the layer lay and turn it on when it is frozen or off, so the objects an App draws on
;;  it are seen and can be used (a frozen layer cannot be made current, and the objects on it
;;  cannot be selected: the outlines of a hatch drawn there could not be hatched). A message
;;  says what was done; the view is regenerated when it was thawed, so the objects already on
;;  it show. Returns lay:
(defun Remote>>Dyl:LayerKeyThaw (lay / doc o fx)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object)))
  (if (and lay
           (tblsearch "LAYER" lay)
           ;;  Left as it is when the user said so (see Remote>>Dyl:LayerKeyAskHidden):
           (/= "No" (cdr (assoc (strcase lay) lk:asked)))
           (not (vl-catch-all-error-p (setq o (vl-catch-all-apply 'vla-Item (list (vla-get-Layers doc) lay)))))
      )
    (progn
      (if (and (= :vlax-true (vla-get-Freeze o))
               (not (vl-catch-all-error-p (vl-catch-all-apply 'vla-put-Freeze (list o :vlax-false))))
          )
        (setq fx (list "thawed"))
      )
      (if (and (= :vlax-false (vla-get-LayerOn o))
               (not (vl-catch-all-error-p (vl-catch-all-apply 'vla-put-LayerOn (list o :vlax-true))))
          )
        (setq fx (append fx (list "turned on")))
      )
      (if fx
        (progn
          (princ (strcat "\nLayer " lay " " (Remote>>LM:lst->str fx " and ") " to draw on it."))
          (if (and (member "thawed" fx) (not *lk:noask*)) (vl-catch-all-apply 'vla-Regen (list doc acActiveViewport)))
        )
      )
    )
  )
  lay
)

;;  Return the layer of a key, created with the key properties when the drawing does not have it.
;;  While auto-phase is on, the key gives its layer in the active phase, created with the
;;  phase color (the color of the key when it keeps it). The layer given is thawed and turned
;;  on when it is frozen or off (see Remote>>Dyl:LayerKeyThaw). A layer that exists with other
;;  properties is checked (see Remote>>Dyl:LayerKeyCheck).
;;  An undefined key uses the layer of the same name, created with the default properties.
;;  An AEC layer override as shipped (its default values) uses the layer of the layer key
;;  style of the drawing (see Remote>>Dyl:LayerKeyAecLayer), else (edited) its own layer.
;;  Returns the current layer when the layer cannot be created:
(defun Remote>>Dyl:LayerKeyLayer (key / lay)
  (setq lay (Remote>>Dyl:LayerKeyLayerOf key))
  (if lk:ask (setq lay (Remote>>Dyl:LayerKeyAskHidden key lay)))
  (Remote>>Dyl:LayerKeyThaw lay)
)

;;  How the layer lay is hidden: "off", "frozen", "off and frozen", nil when it is shown (or
;;  missing):
(defun Remote>>Dyl:LayerKeyHidden (lay / e f o)
  (if (setq e (tblsearch "LAYER" lay))
    (progn
      (setq f (= 1 (logand 1 (cdr (assoc 70 e))))
            o (minusp (cdr (assoc 62 e)))
      )
      (cond
        ((and f o) "off and frozen")
        (f "frozen")
        (o "off")
      )
    )
  )
)

;;  A tool that draws presets binds lk:ask to T (and lk:asked, the answers, to nil) for the
;;  time of one run (Quick Draw, Quick Shape): a layer it is about to draw on (the layer of
;;  the key key, lay) that is off or frozen is then not turned on without asking, once per
;;  layer in that run: Yes turns it on (the default, Remote>>Dyl:LayerKeyThaw), No draws on it
;;  as it is (hidden), Phase (while auto-phase is on) picks another active phase
;;  (Remote>>Dyl:PhaseAsk): the key then gives its layer in that phase, asked again when it
;;  is hidden too. Returns the layer to draw on:
(defun Remote>>Dyl:LayerKeyAskHidden (key lay / st ph kw code)
  (while (and lay
              (not (assoc (strcase lay) lk:asked))
              (setq st (Remote>>Dyl:LayerKeyHidden lay))
         )
    (setq ph (Remote>>Dyl:PhaseAuto-p))
    (initget (if ph "Yes No Phase" "Yes No"))
    (setq kw (getkword (strcat "\nLayer " lay " is " st ". Turn it on? [Yes/No" (if ph "/Phase" "") "] <Yes>: ")))
    (if (= "Phase" kw)
      (if (setq code (Remote>>Dyl:PhaseAsk))
        (progn
          (Remote>>Dyl:PhaseSet code)
          (setq lay (Remote>>Dyl:LayerKeyLayerOf key))
        )
      )
      (setq lk:asked (cons (cons (strcase lay) (cond (kw) ("Yes"))) lk:asked))
    )
  )
  lay
)

;;  The layer of a key, as Remote>>Dyl:LayerKeyLayer gives it (not thawed):
(defun Remote>>Dyl:LayerKeyLayerOf (key / rec lay)
  (setq rec (cond
              ((Remote>>Dyl:LayerKeyGet key))
              ((list (strcase key) key "7" "CONTINUOUS" "Default" "1" "" "0"))
            )
  )
  (cond
    ((and (Remote>>Dyl:LayerKeyAec-p rec)
          (equal rec (assoc (car rec) *lk:defaults*))
          (setq lay (Remote>>Dyl:LayerKeyAecLayer (car rec)))
     )
     (Remote>>Dyl:LayerKeyInPhase lay)
    )
    (T
      (setq rec (Remote>>Dyl:LayerKeyInDrawing rec))
      (if (not (tblsearch "LAYER" (nth 1 rec)))
        (progn
          (if (not (Remote>>Dyl:LayerKeyGet key))
            (princ (strcat "\nLayer key " key " is not defined (see Dyl-LayerKeys): layer " key " is used."))
          )
          (if (snvalid (nth 1 rec)) (Remote>>Dyl:LayerKeyMake rec))
          ;;  Made with its values: not checked again:
          (setq *lk:checked* (cons (Remote>>Dyl:LayerKeyChecked rec) *lk:checked*))
        )
        ;;  An existing layer of a defined key, checked against it:
        (if (Remote>>Dyl:LayerKeyGet key) (Remote>>Dyl:LayerKeyCheck rec))
      )
      (if (tblsearch "LAYER" (nth 1 rec)) (nth 1 rec) (getvar "CLAYER"))
     )
  )
)

;;  Put an object on the layer of a key:
(defun Remote>>Dyl:LayerKeyApply (ent key)
  (if ent
    (vl-catch-all-apply 'vla-put-Layer
                        (list (vlax-ename->vla-object ent) (Remote>>Dyl:LayerKeyLayer key))
    )
  )
)

;;  Linetypes of the .lin files of the support path and of the drawing (upper case, sorted):
(defun Remote>>Dyl:LayerKeyLinetypes (/ lst rec nam)
  (setq lst (Remote>>Dyl:SupportDefs "lin"))
  (while (setq rec (tblnext "LTYPE" (not rec)))
    (setq nam (strcase (cdr (assoc 2 rec))))
    (if (and (not (wcmatch nam "BYLAYER,BYBLOCK,*|*")) (not (member nam lst)))
      (setq lst (cons nam lst))
    )
  )
  (if (not (member "CONTINUOUS" lst)) (setq lst (cons "CONTINUOUS" lst)))
  (acad_strlsort lst)
)

;;-------------------------=={ Object layer keys }==------------------------;;

;;  Auto layer keys: the new objects of a kind (dimensions, leaders, text...) go to the layer
;;  of the layer key assigned to that kind, as the layer keys of AutoCAD Architecture do. The
;;  keys of the kinds are edited in the Object Layer Keys window (Dyl-ObjectLayerKeys, opened
;;  from Dyl-Settings too) and saved to Modules\Dynalisp\Res\ObjectLayerKeys.csv (its user
;;  copy, see Dyl:UserFile): one row per kind, its id and its key ("": none, the object stays
;;  on the current layer). The objects are moved by the reactors of
;;  DynALisp.Windows.dll (Installer\Windows\Reactors.cs, with what ObjectKeys.cs and
;;  LayerKeys.cs of DynALisp.Core.dll give as the functions below: change both), while Auto
;;  layer keys is on (DynalispObjectKeys, off by default, see Dyl-Settings) and the DynALisp
;;  reactors are on.

;;  The kinds of objects: (id label types commands key): types, the entity types (wcmatch
;;  pattern of the DXF names); commands, the commands that make them (pattern, nil: any
;;  command, e.g. a revision cloud is a polyline made by REVCLOUD); key, the default key (the
;;  AEC layer keys of the AIA layer key style, see *lk:aec*). The first kind that matches an
;;  object is its kind:
(setq *olk:objects* '(("Dimension" "Dimensions" "DIMENSION,ARC_DIMENSION,LARGE_RADIAL_DIMENSION" nil "DIMLINE")
                      ("Tolerance" "Geometric tolerances" "TOLERANCE" nil "DIMLINE")
                      ("Leader" "Leaders" "LEADER" nil "ANNOBJ")
                      ("Multileader" "Multileaders" "MULTILEADER" nil "ANNOBJ")
                      ("Text" "Text" "TEXT" nil "ANNOBJ")
                      ("Mtext" "Mtext" "MTEXT" nil "ANNOBJ")
                      ("Table" "Tables" "ACAD_TABLE" nil "SCHEDOBJ")
                      ("RevisionCloud" "Revision clouds" "LWPOLYLINE,POLYLINE" "REVCLOUD" "ANNREV")
                      ("Hatch" "Hatches" "HATCH" nil "HATCH")
                      ("Wipeout" "Wipeouts" "WIPEOUT" nil "ANNMASK")
                      ("Viewport" "Viewports" "VIEWPORT" nil "VIEWPORT")
                      ("Image" "Raster images" "IMAGE" nil "")
                     )
      ;;  Module Res folder (this file loads before Dyl-Paths.lsp sets *dyl:dylres):
      *olk:file*    (strcat (if *dyl:dylres *dyl:dylres (strcat *dyl:dyl "\\Res")) "\\ObjectLayerKeys.csv")
      *olk:header*  '("Object" "Key")
      ;;  Commands whose new objects are left on their layer (wcmatch pattern, with those of
      ;;  auto-phase, see Remote>>Dyl:ObjectKeysSkip): those that copy objects (a copy keeps
      ;;  the layer of its original), bring them in or rebuild them:
      *olk:skip*    (strcat "COPY,MIRROR,ARRAY*,-ARRAY*,OFFSET,ROTATE,SCALE,MOVE,STRETCH,GRIP_*,COPYCLIP,"
                            "CUTCLIP,COPYBASE,INSERT,-INSERT,CLASSICINSERT,XATTACH,XREF,-XREF,IMAGEATTACH,"
                            "BLOCK,-BLOCK,WBLOCK,ATTSYNC,BATTMAN,DIMDISASSOCIATE,DIMREASSOCIATE,DIMBREAK,"
                            "DIMSPACE,TXT2MTXT,TEXTALIGN,MLEADERCOLLECT,MLEADERALIGN,COPYM,LAYOUT,-LAYOUT,"
                            "LAYOUTWIZARD,MVSETUP,CHSPACE,MATCHPROP,PURGE,-PURGE,UNDO,U"
                    )
)

;;  The commands whose new objects are left on their layer: *olk:skip* and those of auto-phase
;;  (*ph:skip*, they edit, split or bring in objects; Remote\Dyl-LayerPhase.lsp loads after
;;  this file, so read when used):
(defun Remote>>Dyl:ObjectKeysSkip ()
  (strcat *olk:skip* (if *ph:skip* (strcat "," *ph:skip*) ""))
)

;;  The keys of the kinds by default: ((id key) ...):
(defun Remote>>Dyl:ObjectKeysDefaults ()
  (mapcar '(lambda (o) (list (car o) (nth 4 o))) *olk:objects*)
)

;;  The keys of the kinds ((id key) ...), in the order of *olk:objects*: those of
;;  ObjectLayerKeys.csv, a kind missing from it (or of an older file) its default key:
(defun Remote>>Dyl:ObjectKeysRead (/ rows r)
  (setq rows (mapcar '(lambda (x) (cons (strcase (car x)) (strcase (cadr x))))
                     (cond ((Remote>>Dyl:CsvRead (Dyl:UserFile *olk:file*) 2)) ('()))
             )
  )
  (mapcar '(lambda (o) (list (car o) (if (setq r (assoc (strcase (car o)) rows)) (cdr r) (nth 4 o))))
          *olk:objects*
  )
)

;;  Write the keys of the kinds lst (its user copy), T on success (nil if the file is open
;;  in Excel):
(defun Remote>>Dyl:ObjectKeysWrite (lst)
  (Remote>>Dyl:CsvWrite (cons *olk:header* lst) (Dyl:UserFileW *olk:file*))
)

;;  The kind of an object of the entity type typ made by the command cmd (upper case): its
;;  row of *olk:objects*, nil when it is none of them:
(defun Remote>>Dyl:ObjectKeysKind (typ cmd)
  (vl-some '(lambda (o) (if (and (wcmatch typ (nth 2 o)) (or (not (nth 3 o)) (wcmatch cmd (nth 3 o)))) o))
           *olk:objects*
  )
)

;;  T when Auto layer keys is on (user setting, off by default):
(defun Remote>>Dyl:ObjectKeysAuto-p ()
  (= "1" (getenv "DynalispObjectKeys"))
)

;;  T when Auto layer keys runs: on, and the DynALisp reactors on too (Dyl-Settings), since its
;;  objects are moved by the reactors of DynALisp.Windows.dll (Installer\Windows\Reactors.cs):
(defun Remote>>Dyl:ObjectKeysAutoOn-p ()
  (and (Remote>>Dyl:ObjectKeysAuto-p) (Dyl:ReactorsOn-p))
)

;;  Turn Auto layer keys on or off (every drawing, from the next command):
(defun Remote>>Dyl:ObjectKeysAutoSet (on)
  (setenv "DynalispObjectKeys" (if on "1" "0"))
  (princ (strcat "\nAuto layer keys "
                 (if on "on" "off")
                 (if (and on (not (Dyl:ReactorsOn-p))) " (it runs once the DynALisp reactors are on, Dyl-Settings)." ".")
         )
  )
)

;;-------------------------=={ Window }==------------------------;;

;;  The Layer Keys window, Res\Dyl-LayerKeys.xaml, shown by Remote>>Dyl:LayerKeyDialog. The
;;  keys are the rows of its list "keys", edited in the window (Installer\Windows\Engine\
;;  Rows.cs): the 9 values of a key, then 9 "1" for a default key (its key locked, never
;;  deleted) and 10 what its layer is in this drawing (for the keys as saved). Several keys
;;  can be selected and edited at once (see CONVENTIONS.md, Windows): a value changed goes to
;;  every key selected; the key name and Copy are for one key only; Delete is for custom keys
;;  only, Reset key for the default keys modified. Sort by and the color swatch close the
;;  window, and the Lisp shows it again on the keys as edited.

;;  The sorts of the list (*lk:sort*: the one picked, kept for the session):
(setq *lk:sorts* '("Key" "Layer" "Color" "Linetype" "Lineweight" "Description" "Status"))

;;  Status of the key r, for the Status sort: custom, then modified, then AEC layer
;;  overrides, then the default keys as shipped:
(defun Remote>>Dyl:LayerKeyRank (r / d)
  (setq d (assoc (car r) *lk:defaults*))
  (cond
    ((not d) "1")
    ((not (equal (Remote>>Dyl:LayerKeyOf r) d)) "2")
    ((Remote>>Dyl:LayerKeyAec-p r) "3")
    ("4")
  )
)

;;  The 9 values of the key of the row r of the window:
(defun Remote>>Dyl:LayerKeyOf (r / i res)
  (setq i 0)
  (repeat 9
    (setq res (cons (cond ((nth i r)) ("")) res)
          i   (1+ i)
    )
  )
  (reverse res)
)

;;  Sort key of the row r for the sort srt, in upper case, the key last:
(defun Remote>>Dyl:LayerKeySortKey (r srt)
  (strcase
    (strcat
      (cond
        ((= "Layer" srt) (nth 1 r))
        ((= "Color" srt) (substr (strcat "00" (nth 2 r)) (strlen (nth 2 r))))
        ((= "Linetype" srt) (nth 3 r))
        ;;  "Default" first, then the lineweights ("0.25": all of the same length):
        ((= "Lineweight" srt) (if (= "Default" (nth 4 r)) "" (nth 4 r)))
        ((= "Description" srt) (nth 6 r))
        ((= "Status" srt) (Remote>>Dyl:LayerKeyRank r))
        ("")
      )
      "\t"
      (car r)
    )
  )
)

;;  What the layer of the key r is in this drawing (in the active phase while auto-phase is
;;  on): missing, the same, or what differs:
(defun Remote>>Dyl:LayerKeyDrawingText (r / lay d)
  (setq lay (Remote>>Dyl:LayerKeyName r)
        d   (Remote>>Dyl:LayerKeyDiffs (Remote>>Dyl:LayerKeyInDrawing r))
  )
  (strcat
    (if (/= lay (nth 1 r)) (strcat "Active phase: the layer " lay " ") (strcat "The layer " lay " "))
    (cond
      ((not (tblsearch "LAYER" lay)) "is missing in this drawing: it is created with these values when used.")
      (d (strcat "differs in this drawing (" (Remote>>LM:lst->str d "; ") "): updating it is offered when it is used."))
      ("exists in this drawing with these values.")
    )
  )
)

;;  The row of the window of the key r:
(defun Remote>>Dyl:LayerKeyRow (r)
  (append (Remote>>Dyl:LayerKeyOf r)
          (list (if (assoc (car r) *lk:defaults*) "1" "0") (Remote>>Dyl:LayerKeyDrawingText r))
  )
)

;;  The rows rows sorted by srt, those selected (the indexes sel) selected again: (rows sel):
(defun Remote>>Dyl:LayerKeySortRows (rows sel srt / i pairs)
  (setq i -1
        pairs (mapcar '(lambda (r) (cons (Remote>>Dyl:LayerKeySortKey r srt) (cons (member (setq i (1+ i)) sel) r))) rows)
        pairs (vl-sort pairs '(lambda (a b) (< (car a) (car b))))
        i     -1
  )
  (list (mapcar 'cddr pairs) (vl-remove nil (mapcar '(lambda (x) (setq i (1+ i)) (if (cadr x) i)) pairs)))
)

;;  Why the rows rows cannot be saved, with the index of the first row at fault: (msg . i),
;;  nil when they can (the window checks the key shown; the Lisp checks them all):
(defun Remote>>Dyl:LayerKeyProblem (rows / i seen res k)
  (setq i -1)
  (foreach r rows
    (setq i (1+ i)
          k (strcase (vl-string-trim " \t" (car r)))
    )
    (if (not res)
      (setq res
             (cond
               ((= "" k) (cons "A layer key has no name." i))
               ((not (snvalid k)) (cons (strcat "The key \"" k "\" holds characters that are not allowed.") i))
               ((member k seen) (cons (strcat "Two layer keys are named \"" k "\".") i))
               ((= "" (vl-string-trim " \t" (nth 1 r))) (cons (strcat "The layer key " k " has no layer name.") i))
               ((not (snvalid (vl-string-trim " \t" (nth 1 r))))
                (cons (strcat "The layer name of the key " k " holds characters that are not allowed.") i)
               )
               ((not (and (wcmatch (nth 2 r) "#,##,###") (<= 1 (atoi (nth 2 r)) 255)))
                (cons (strcat "The color of the key " k " must be a number from 1 to 255.") i)
               )
             )
      )
    )
    (setq seen (cons k seen))
  )
  res
)

;;  The keys of the rows of the window, as LayerKeys.csv keeps them:
(defun Remote>>Dyl:LayerKeyOfRows (rows)
  (mapcar '(lambda (r / k)
             (setq k (Remote>>Dyl:LayerKeyOf r))
             (Remote>>Dyl:ListSubst
               (Remote>>Dyl:ListSubst
                 (Remote>>Dyl:ListSubst k 0 (strcase (vl-string-trim " \t" (car k))))
                 1
                 (vl-string-trim " \t" (nth 1 k))
               )
               2
               (itoa (atoi (nth 2 k)))
             )
           )
          rows
  )
)

;;  The values of the window (it uses the variables of Remote>>Dyl:LayerKeyDialog):
(defun Remote>>Dyl:LayerKeyWinVals ()
  (append
    (list (cons "keys/rows" lk:rows)
          (list "keys/new" (list "NEWKEY" "NewLayer" "7" "CONTINUOUS" "Default" "1" "" "0" "0" "0" ""))
          (cons "keys/defs" lk:defs)
          (cons "keys.sel" (Remote>>LM:lst->str (mapcar 'itoa lk:sel) " "))
          (cons "ltp/list" (mapcar '(lambda (x) (if (member x lk:found) x (strcat x "   (not found)"))) lk:ltps))
          (cons "ltp/vals" lk:ltps)
          (cons "lwt/list" (mapcar '(lambda (x) (if (= "Default" x) x (strcat x " mm"))) *lk:weights*))
          (cons "lwt/vals" *lk:weights*)
          (cons "srt/list" *lk:sorts*)
          (cons "srt" (itoa (cond ((vl-position lk:srt *lk:sorts*)) (0))))
          (cons "flt" (cond (lk:flt) ("")))
          (cons "pick" (if lk:pick "1" "0"))
          (cons "lkt" "Double-click a key to use it (the keys are saved, as with OK).")
          (cons "error" (cond (lk:msg) ("")))
    )
  )
)

;;  Show the Layer Keys window, with the key sel selected first (nil: the first key).
;;  OK writes LayerKeys.csv. Returns T when the keys were saved:
(defun Remote>>Dyl:LayerKeyDialog (sel / lk:rows lk:defs lk:sel lk:flt lk:srt lk:msg lk:found lk:ltps res sta out
                                     aci i x
                                  )
  (setq lk:rows  (mapcar 'Remote>>Dyl:LayerKeyRow (Remote>>Dyl:LayerKeyRead))
        lk:defs  (mapcar 'Remote>>Dyl:LayerKeyRow *lk:defaults*)
        lk:srt   (if (member *lk:sort* *lk:sorts*) *lk:sort* "Key")
        lk:flt   ""
        lk:found (Remote>>Dyl:LayerKeyLinetypes)
        lk:ltps  lk:found
        x        (Remote>>Dyl:LayerKeySortRows
                   lk:rows
                   (list (cond ((vl-position (strcase (cond (sel) (""))) (mapcar 'car lk:rows))) (0)))
                   lk:srt
                 )
        lk:rows  (car x)
        lk:sel   (cadr x)
  )
  ;;  The linetypes used by the keys stay selectable even when they are not found:
  (foreach r (append *lk:defaults* lk:rows)
    (if (not (member (nth 3 r) lk:ltps)) (setq lk:ltps (cons (nth 3 r) lk:ltps)))
  )
  (setq lk:ltps (acad_strlsort lk:ltps))
  ;;  Sort by (5) and the color swatch (6) close the window: the Lisp does what they ask and
  ;;  shows it again; OK (1) and a key double-clicked to pick it (4) are checked first:
  (while
    (progn
      (setq res    (Dyl:WinShow "Dyl-LayerKeys.xaml" (Remote>>Dyl:LayerKeyWinVals))
            sta    (car res)
            lk:msg nil
      )
      (if (and sta (/= 0 sta))
        (setq lk:rows (cond ((cdr (assoc "keys/rows" (cdr res)))) (lk:rows))
              lk:sel  (read (strcat "(" (cond ((cdr (assoc "keys.sel" (cdr res)))) ("")) ")"))
              lk:flt  (cdr (assoc "flt" (cdr res)))
        )
      )
      (cond
        ((= 5 sta)
         (setq lk:srt    (cond ((nth (atoi (cond ((cdr (assoc "srt" (cdr res)))) ("0"))) *lk:sorts*)) ("Key"))
               *lk:sort* lk:srt
               x         (Remote>>Dyl:LayerKeySortRows lk:rows lk:sel lk:srt)
               lk:rows   (car x)
               lk:sel    (cadr x)
         )
        )
        ((= 6 sta)
         (if (and lk:sel (setq aci (acad_colordlg (max 1 (atoi (nth 2 (nth (car lk:sel) lk:rows)))) nil)))
           (foreach j lk:sel
             (setq lk:rows (Remote>>Dyl:ListSubst lk:rows j (Remote>>Dyl:ListSubst (nth j lk:rows) 2 (itoa aci))))
           )
         )
        )
        ((not (member sta '(1 4))) nil)
        ((setq x (Remote>>Dyl:LayerKeyProblem lk:rows))
         (setq lk:msg (car x)
               lk:sel (list (cdr x))
               lk:flt ""
         )
        )
        ((and (= 4 sta) (not (and lk:sel (Remote>>Dyl:LayerKeyMaterial-p (car (nth (car lk:sel) lk:rows))))))
         (setq lk:msg "This key is kept for compatibility only: it cannot be given to a material or a border.")
        )
        ((setq out t)
         (if (= 4 sta) (setq lk:picked (strcase (vl-string-trim " \t" (car (nth (car lk:sel) lk:rows))))))
         nil
        )
      )
      (and sta (not out) (member sta '(1 4 5 6)))
    )
  )
  (cond
    ((not out) nil)
    ;;  Saved: the layers of the keys are checked again against the keys as saved:
    ((Remote>>Dyl:LayerKeyWrite (Remote>>Dyl:LayerKeyOfRows lk:rows)) (setq *lk:checked* nil) T)
    ((alert (strcat "\nError: the layer keys could not be saved to\n" (Dyl:UserFileW *lk:file*) "\n(is it open in Excel?)")))
  )
)

;;  Show the Layer Keys window to pick a key (from the windows of Quick Draw, Quick Shape,
;;  Materials and Object Layer Keys), on the key sel: the same window, where a double-click on
;;  a key also saves the keys and closes it. Returns the key double-clicked once saved, nil
;;  on OK or Cancel:
(defun Remote>>Dyl:LayerKeyPick (sel / lk:pick lk:picked)
  (setq lk:pick t)
  (if (Remote>>Dyl:LayerKeyDialog sel) lk:picked)
)

(princ)
