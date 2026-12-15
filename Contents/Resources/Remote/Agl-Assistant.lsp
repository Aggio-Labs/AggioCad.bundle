;; Agl-Assistant.lsp - the extension of DynALisp to the Assistant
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

;;  The extension of DynALisp to the Assistant, the Aggio Labs Assistant for AutoCAD, a plugin
;;  installed on its own (Aggio-Labs/Assistant-forAutocad, Extensions.cs): what
;;  DynALisp knows (the materials of the regions of a detail, the assemblies, the presets) and
;;  what it does (a material given, a Quick Draw preset), as tools of the Assistant while
;;  DynALisp is loaded. The Assistant itself knows AutoCAD only.
;;
;;  Each drawing announces it (at the end of this file), when the plugin is loaded:
;;    (AggioLabs:Extension "dynalisp" "Remote>>Agl:AssistantCall" tools prompt)
;;  then the plugin calls (Remote>>Agl:AssistantCall op args) with Application.Invoke, in the
;;  command context of AutoCAD (Lisp.cs of the plugin), never while a command
;;  runs; a write in one undo group of the plugin, once the user approved its card:
;;    "Tools"   nil            the tools: their name, description, JSON Schema, write or read
;;    "Prompt"  nil            the instructions of DynALisp (Res\Assistant\Extension.txt)
;;    "Card"    (tool input)   the card of a write: its sentence and the objects it changes
;;    "Call"    (tool input)   the tool
;;  input is the input of the tool, a list of pairs: (cdr (assoc "handles" input)).
;;
;;  An answer is a list of pairs (("key" . value) ...), read by the plugin as a JSON object:
;;  a value is a string, a number, T, nil (null), a list of values, or such a list of pairs
;;  (an object); (("error" . message)) when the call failed, the message given to Claude.
;;
;;  The Assistant keeps the rules (a read allowed, a write approved, one U); this file only
;;  answers. It loads an App only when it is turned on (Quick Draw), never turns one on, and
;;  says a value it does not have unknown, never made up.

;;;  The call op on its arguments args, its errors caught:
(defun Remote>>Agl:AssistantCall (op args / f r)
  (setq f (cond
            ((= op "Tools") 'Remote>>Agl:AssistantTools)
            ((= op "Prompt") 'Remote>>Agl:AssistantPrompt)
            ((= op "Card") 'Remote>>Agl:AssistantCard)
            ((= op "Call") 'Remote>>Agl:AssistantTool)
          )
  )
  (cond
    ((not f) (list (cons "error" (strcat "Unknown call of the Assistant: " (vl-princ-to-string op)))))
    ((vl-catch-all-error-p (setq r (vl-catch-all-apply f (list args))))
     (list (cons "error" (strcat "Lisp error: " (vl-catch-all-error-message r))))
    )
    (r)
    ((list (cons "done" T)))
  )
)
(vl-acad-defun 'Remote>>Agl:AssistantCall)

;;---------------------------=={ The tools }==---------------------------;;

;;;  A tool: its name, description, JSON Schema (a text), write (T: approved on a card first)
;;;  and what the palette says while it runs:
(defun Remote>>Agl:AssistantSpec (name desc schema write activity)
  (list (cons "name" name) (cons "description" desc) (cons "schema" schema) (cons "write" write) (cons "activity" activity))
)

;;  The JSON of the handles given to a tool:
(setq *agl:asthandles* "{\"type\":\"array\",\"items\":{\"type\":\"string\",\"description\":\"A handle, as given by the other tools (\\\"2F1\\\")\"},\"description\":\"The handles of the objects\"}")

;;;  Return the tools of DynALisp given to the Assistant (op "Tools", args unused): ("tools"
;;;  spec ...), each spec made by Remote>>Agl:AssistantSpec.
(defun Remote>>Agl:AssistantTools (args)
  (list
    (cons "tools"
          (list
            (Remote>>Agl:AssistantSpec
              "get_materials"
              "The regions of a 2D detail and what they are made of: the hatches and closed curves that carry an AggioCad material (the objects given, else the selection, else the current space), with their area (drawing units and m2) and AggioCad data (material, tool, preset, assembly, layer, role, climate), the total area of each material, and the data of the materials in SI (thermal conductivity, density, fixed resistance, hatch). The base of a thermal resistance or a simulation of the detail."
              (strcat "{\"type\":\"object\",\"properties\":{\"handles\":" *agl:asthandles*
                      ",\"space\":{\"type\":\"string\",\"description\":\"Read this space (\\\"current\\\", \\\"model\\\" or a layout) even when objects are selected\"}"
                      ",\"window\":{\"type\":\"array\",\"items\":{\"type\":\"number\"},\"description\":\"[xmin, ymin, xmax, ymax]: only the regions whose bounding box touches it\"}"
                      ",\"untagged\":{\"type\":\"boolean\",\"description\":\"Also the hatches and closed curves without a material (default: true for the objects given or selected, false for a space)\"}"
                      ",\"offset\":{\"type\":\"integer\",\"description\":\"The first region of the page (0 by default)\"}}}"
              )
              nil
              "Reading the materials"
            )
            (Remote>>Agl:AssistantSpec
              "get_assembly"
              "An assembly of Quick Draw (a wall, floor or roof of layers, the NBC 2020 assemblies W1a, F4c... and those of the user): its layers (material, thickness in drawing units and mm, load-bearing, framing and its share, low permeance), its thermal resistance and mass per area (the air films not counted), the resistance of its continuous layers, its low permeance ratio, its fire-resistance ratings, STC and IIC."
              "{\"type\":\"object\",\"properties\":{\"id\":{\"type\":\"string\",\"description\":\"The id of the assembly (list_presets, kind assemblies)\"}},\"required\":[\"id\"]}"
              nil
              "Reading an assembly"
            )
            (Remote>>Agl:AssistantSpec
              "list_presets"
              "Lists what AggioCad draws with, filtered, a page of 200 at a time: the Quick Draw presets, the Quick Shape presets, the materials (with their data in SI), the hatch presets, the layer keys, or the assemblies."
              (strcat "{\"type\":\"object\",\"properties\":{"
                      "\"kind\":{\"type\":\"string\",\"description\":\"quick_draw, quick_shape, materials, hatch_presets, layer_keys or assemblies\"}"
                      ",\"search\":{\"type\":\"string\",\"description\":\"Words that every item listed has (in its id, name, group...), case ignored\"}"
                      ",\"group\":{\"type\":\"string\",\"description\":\"Only the items of this group\"}"
                      ",\"offset\":{\"type\":\"integer\",\"description\":\"The first item of the page (0 by default)\"}},\"required\":[\"kind\"]}"
              )
              nil
              "Reading the presets"
            )
            (Remote>>Agl:AssistantSpec
              "explain_lineweights"
              "Why objects are shown as wide as they are with Scaled lineweights of AggioCad (lineweights drawn at their plotted width for the scale of the view, in place of LWDISPLAY): the setting, the scale of the current view, the plot style table, then each curve of each object (those of a block or a dimension grouped when alike) with its layer, colour and lineweight and where they come from (ByLayer, ByBlock, layer 0 of a block), the pen of the plot style table, the scale of the blocks it is in and the width drawn, or why AutoCAD shows it. Ask it when a line looks too thick or too thin."
              (strcat "{\"type\":\"object\",\"properties\":{\"handles\":" *agl:asthandles* "},\"required\":[\"handles\"]}")
              nil
              "Reading the lineweights"
            )
            (Remote>>Agl:AssistantSpec
              "dynalisp_action"
              "Runs a tool of AggioCad on objects, in one change the user approves first and undoes with one U: assign_material gives a material to hatches and closed curves (as Pst-MaterialAssign; material \"\" takes it off), quick_draw hatches closed outlines with a Quick Draw preset, its material, hatch and border (as its method Select closed objects; draw the outline first with create_entities)."
              (strcat "{\"type\":\"object\",\"properties\":{"
                      "\"action\":{\"type\":\"string\",\"description\":\"assign_material or quick_draw\"}"
                      ",\"handles\":" *agl:asthandles*
                      ",\"material\":{\"type\":\"string\",\"description\":\"assign_material: the id of the material (list_presets, kind materials)\"}"
                      ",\"preset\":{\"type\":\"string\",\"description\":\"quick_draw: the id of the Quick Draw preset (list_presets, kind quick_draw)\"}},\"required\":[\"action\",\"handles\"]}"
              )
              T
              "Running a tool of AggioCad"
            )
          )
    )
  )
)

;;;  The instructions of DynALisp added to those of the Assistant (Extension.txt, or its User
;;;  copy):
(defun Remote>>Agl:AssistantPrompt (args / f)
  (if (setq f (findfile (Agl:UserFile (strcat *agl:res "\\Assistant\\Extension.txt"))))
    (list (cons "file" f))
  )
)

;;;  The value of key of the input of a tool:
(defun Remote>>Agl:AssistantIn (key input)
  (cdr (assoc key input))
)

;;;  The tool (car args) on its input (cadr args):
(defun Remote>>Agl:AssistantTool (args / tool in)
  (setq tool (car args)
        in   (cadr args)
  )
  (cond
    ((= tool "get_materials") (Remote>>Agl:AssistantGetMaterials in))
    ((= tool "get_assembly") (Remote>>Agl:AssistantAssembly (list (Remote>>Agl:AssistantIn "id" in))))
    ((= tool "list_presets") (Remote>>Agl:AssistantListPresets in))
    ((= tool "dynalisp_action") (Remote>>Agl:AssistantAction in))
    ((= tool "explain_lineweights") (Remote>>Agl:AssistantLineweights in))
    ((list (cons "error" (strcat "Unknown tool of AggioCad: " (vl-princ-to-string tool)))))
  )
)

;;;  n objects (the plural with s), as a card says it:
(defun Remote>>Agl:AssistantCount (n noun)
  (strcat (itoa n) " " noun (if (= 1 n) "" "s"))
)

;;;  The action of the input of dynalisp_action, or an error: (action handles) or (("error" . m)):
(defun Remote>>Agl:AssistantActionOf (in / act hs)
  (setq act (strcase (vl-princ-to-string (Remote>>Agl:AssistantIn "action" in)) T)
        hs  (Remote>>Agl:AssistantHandles in)
  )
  (cond
    ((not (member act '("assign_material" "quick_draw"))) (list (cons "error" "action: assign_material or quick_draw.")))
    ((not hs) (list (cons "error" "handles: give the objects.")))
    ((> (length hs) 500) (list (cons "error" "handles: 500 at most a call.")))
    ((and (= act "assign_material") (not (= 'STR (type (Remote>>Agl:AssistantIn "material" in)))))
     (list (cons "error" "material: give the id of a material (\"\" takes it off)."))
    )
    ((and (= act "quick_draw") (not (= 'STR (type (Remote>>Agl:AssistantIn "preset" in)))))
     (list (cons "error" "preset: give the id of a Quick Draw preset."))
    )
    ((list act hs))
  )
)

;;;  The card of a write (dynalisp_action): its sentence and the objects it changes:
(defun Remote>>Agl:AssistantCard (args / in a m)
  (setq in (cadr args))
  (cond
    ((/= (car args) "dynalisp_action") (list (cons "error" (strcat "Not a write of AggioCad: " (vl-princ-to-string (car args))))))
    ((= 'STR (type (car (setq a (Remote>>Agl:AssistantActionOf in)))))
     (list (cons "title"
                 (cond
                   ((= (car a) "quick_draw")
                    (strcat "Hatch " (Remote>>Agl:AssistantCount (length (cadr a)) "outline") " with the Quick Draw preset " (Remote>>Agl:AssistantIn "preset" in))
                   )
                   ((= "" (setq m (Remote>>Agl:AssistantIn "material" in)))
                    (strcat "Take the material off " (Remote>>Agl:AssistantCount (length (cadr a)) "object"))
                   )
                   ((strcat "Give the material " m " to " (Remote>>Agl:AssistantCount (length (cadr a)) "object")))
                 )
           )
           (cons "handles" (cadr a))
     )
    )
    (a)
  )
)

;;;  dynalisp_action, once approved:
(defun Remote>>Agl:AssistantAction (in / a)
  (setq a (Remote>>Agl:AssistantActionOf in))
  (cond
    ((not (= 'STR (type (car a)))) a)
    ((= (car a) "assign_material") (Remote>>Agl:AssistantAssign (list (Remote>>Agl:AssistantIn "material" in) (cadr a))))
    ((Remote>>Agl:AssistantQuickDraw (list (Remote>>Agl:AssistantIn "preset" in) (cadr a))))
  )
)

;;---------------------------=={ Helpers }==-----------------------------;;

;;;  The number of the text s ("" or not a number: nil), a decimal comma read as a point:
(defun Remote>>Agl:AssistantNum (s)
  (if (= 'STR (type s)) (distof (vl-string-translate "," "." s) 2))
)

;;;  The row of id among rows (its first column, any case), nil when none:
(defun Remote>>Agl:AssistantFind (id rows / u)
  (if (= 'STR (type id))
    (progn
      (setq u (strcase id))
      (vl-some '(lambda (r) (if (= u (strcase (car r))) r)) rows)
    )
  )
)

;;;  The column named col of the row of the presets of the tool key (its header):
(defun Remote>>Agl:AssistantCol (key col row / i)
  (if (setq i (vl-position col (Remote>>Agl:PresetProp key 'header))) (nth i row))
)

;;;  The presets of the tool key as saved, with the default presets missing from its file
;;;  (an older user copy), as written (no fix of an App): the rows with an id:
(defun Remote>>Agl:AssistantRows (key / lst)
  (setq lst (Remote>>Agl:PresetCsv key))
  (foreach x (Agl:CsvRead (Remote>>Agl:PresetDefault key) (length (Remote>>Agl:PresetProp key 'header)))
    (if (not (Remote>>Agl:AssistantFind (car x) lst)) (setq lst (append lst (list x))))
  )
  (vl-remove-if '(lambda (r) (= "" (car r))) lst)
)

;;;  Why the functions of Quick Draw are not defined, nil once they are: its Apps file loaded
;;;  when it is turned on in the Startup Suite, never while it is off (the user turns it on):
(defun Remote>>Agl:AssistantNeedQuickDraw (/ pth)
  (setq pth (Remote>>Agl:PresetProp "QuickDraw" 'path))
  (cond
    ((and Agl:QuickDrawAsmRead Agl:QuickDrawGet Agl:QuickDrawMat) nil)
    ((not (Agl:SuiteFileOn-p pth))
     "Quick Draw is turned off in the Startup Suite (Agl-Suite): its presets and assemblies are read through it. Ask the user to turn it on."
    )
    ((and (Agl:SuiteFileLoad pth) Agl:QuickDrawAsmRead Agl:QuickDrawGet Agl:QuickDrawMat) nil)
    ("Quick Draw could not be loaded (Agl-QuickDraw.lsp).")
  )
)

;;--------------------------=={ Materials }==----------------------------;;

;;;  The hatch preset id among the hatch presets hps, as "name (pattern)"; nil without one:
(defun Remote>>Agl:AssistantHatch (id hps / h)
  (cond
    ((or (not id) (= "" id)) nil)
    ((setq h (Remote>>Agl:AssistantFind id hps))
     (strcat (nth 2 h) (if (/= "" (nth 3 h)) (strcat " (" (nth 3 h) ")") " (no pattern)"))
    )
    ((strcat id " (missing hatch preset)"))
  )
)

;;;  The material row m (Materials.csv: its data in SI) as an object, its hatch presets among hps:
(defun Remote>>Agl:AssistantMaterial (m hps)
  (list (cons "id" (car m))
        (cons "group" (nth 1 m))
        (cons "name" (nth 2 m))
        (cons "cut" (Remote>>Agl:AssistantHatch (nth 3 m) hps))
        (cons "surface" (Remote>>Agl:AssistantHatch (if (= "" (nth 4 m)) (nth 3 m) (nth 4 m)) hps))
        (cons "conductivity" (Remote>>Agl:AssistantNum (nth 5 m)))
        (cons "density" (Remote>>Agl:AssistantNum (nth 6 m)))
        (cons "resistance" (Remote>>Agl:AssistantNum (nth 7 m)))
  )
)

;;;  The materials of the ids of args (nil: every material), their data in SI:
(defun Remote>>Agl:AssistantMaterials (args / b m res)
  (setq b (Remote>>Agl:MaterialBoth))
  (foreach id (cond (args) ((mapcar 'car (cadr b))))
    (setq res (cons (if (setq m (Remote>>Agl:AssistantFind id (cadr b)))
                      (Remote>>Agl:AssistantMaterial m (car b))
                      (list (cons "id" id) (cons "missing" T))
                    )
                    res
              )
    )
  )
  (list (cons "units" "SI: conductivity W/m.K, density kg/m3, resistance (fixed, for what the thickness does not give) m2.K/W; null: not known")
        (cons "materials" (reverse res))
  )
)

;;--------------------------=={ Assemblies }==---------------------------;;

;;;  The assemblies of Quick Draw, without their layers:
(defun Remote>>Agl:AssistantAssemblies (args / err)
  (if (setq err (Remote>>Agl:AssistantNeedQuickDraw))
    (list (cons "error" err))
    (list (cons "assemblies"
                (mapcar '(lambda (a)
                           (list (cons "id" (car a))
                                 (cons "group" (nth 1 a))
                                 (cons "name" (nth 2 a))
                                 (cons "description" (nth 8 a))
                                 (cons "layers" (length (Remote>>Agl:MaterialLayers (nth 3 a))))
                           )
                         )
                        (Agl:QuickDrawAsmRead)
                )
          )
    )
  )
)

;;;  A layer l of an assembly (see Remote>>Agl:MaterialLayers), its materials among mats, u the
;;;  metres of a drawing unit:
(defun Remote>>Agl:AssistantLayer (l mats u / th m v fr)
  (setq th (cond ((Remote>>Agl:AssistantNum (caddr l))) (0.0))
        m  (Remote>>Agl:AssistantFind (cadr l) mats)
        v  (Remote>>Agl:MaterialLayerValues l mats)
        fr (nth 8 l)
  )
  (list (cons "material" (cadr l))
        (cons "material_name" (if m (nth 2 m) "(missing material)"))
        (cons "thickness" th)
        (cons "thickness_mm" (* th u 1000.0))
        (cons "load_bearing" (= "1" (nth 6 l)))
        (cons "framing"
              (if fr
                (list (cons "material" (car fr))
                      (cons "material_name" (if (setq m (Remote>>Agl:AssistantFind (car fr) mats)) (nth 2 m) "(missing material)"))
                      (cons "percent" (Remote>>Agl:AssistantNum (cadr fr)))
                )
              )
        )
        (cons "variable_thickness" (= "1" (nth 9 l)))
        (cons "low_permeance" (= "1" (nth 10 l)))
        (cons "resistance" (car v))
        (cons "mass_per_area" (cadr v))
  )
)

;;;  The assembly of id (the first of args) with its layers and its data, in the units of the
;;;  drawing (see Remote>>Agl:MaterialAssemblyData):
(defun Remote>>Agl:AssistantAssembly (args / err a ls mats u d th)
  (cond
    ((setq err (Remote>>Agl:AssistantNeedQuickDraw)) (list (cons "error" err)))
    ((not (and (= 'STR (type (car args))) (setq a (Agl:QuickDrawAsmGet (car args)))))
     (list (cons "error" (strcat "No assembly " (vl-princ-to-string (car args)) ": list them with list_presets (kind assemblies).")))
    )
    (T
     (setq ls   (Remote>>Agl:MaterialLayers (nth 3 a))
           mats (cadr (Remote>>Agl:MaterialBoth))
           u    (Remote>>Agl:MaterialUnitMetres)
           d    (Remote>>Agl:MaterialAssemblyData ls mats (nth 6 a))
           th   (apply '+ (cons 0.0 (mapcar '(lambda (l) (cond ((Remote>>Agl:AssistantNum (caddr l))) (0.0))) ls)))
     )
     (list (cons "id" (car a))
           (cons "group" (nth 1 a))
           (cons "name" (nth 2 a))
           (cons "description" (nth 8 a))
           (cons "exterior_side" (if (= "Last" (nth 6 a)) "the last layer" "the first layer"))
           (cons "fire_rating_min" (Remote>>Agl:AssistantNum (nth 9 a)))
           (cons "fire_rating_non_load_bearing_min" (Remote>>Agl:AssistantNum (nth 10 a)))
           (cons "stc" (Remote>>Agl:AssistantNum (nth 11 a)))
           (cons "iic" (Remote>>Agl:AssistantNum (nth 12 a)))
           (cons "units"
                 (strcat "thickness in drawing units (and mm); "
                         (if (Remote>>Agl:MaterialImperial-p)
                           "resistance R in h.ft2.F/Btu, mass in lb/ft2"
                           "resistance RSI in m2.K/W, mass in kg/m2"
                         )
                         "; the air films are not counted"
                 )
           )
           (cons "thickness" th)
           (cons "thickness_mm" (* th u 1000.0))
           (cons "thermal_resistance" (car d))
           (cons "layers_without_resistance" (caddr d))
           (cons "mass_per_area" (cadr d))
           (cons "layers_without_mass" (cadddr d))
           (cons "continuous_layers_resistance" (nth 4 d))
           (cons "continuous_layers_without_resistance" (nth 5 d))
           (cons "low_permeance_ratio" (if (and (nth 6 d) (minusp (nth 6 d))) "unknown" (nth 6 d)))
           (cons "summary" (Remote>>Agl:MaterialAssemblyText d))
           (cons "layers" (mapcar '(lambda (l) (Remote>>Agl:AssistantLayer l mats u)) ls))
     )
    )
  )
)

;;---------------------------=={ Presets }==-----------------------------;;

;;;  The presets of the kind of args: QuickDraw, QuickShape, Material, HatchPreset or LayerKey:
(defun Remote>>Agl:AssistantPresets (args / k)
  (setq k (strcase (vl-princ-to-string (car args))))
  (cond
    ((= k "QUICKDRAW")
     (list (cons "presets"
                 (mapcar '(lambda (r)
                            (list (cons "id" (car r))
                                  (cons "group" (nth 1 r))
                                  (cons "name" (nth 2 r))
                                  (cons "material" (nth 3 r))
                                  (cons "method" (nth 4 r))
                                  (cons "view" (Remote>>Agl:AssistantCol "QuickDraw" "View" r))
                                  (cons "assembly"
                                        (if (= "1" (Remote>>Agl:AssistantCol "QuickDraw" "AssemblyOn" r))
                                          (Remote>>Agl:AssistantCol "QuickDraw" "Assembly" r)
                                        )
                                  )
                            )
                          )
                         (Remote>>Agl:AssistantRows "QuickDraw")
                 )
           )
     )
    )
    ((= k "QUICKSHAPE")
     (list (cons "presets"
                 (mapcar '(lambda (r)
                            (list (cons "id" (car r))
                                  (cons "group" (nth 1 r))
                                  (cons "name" (nth 2 r))
                                  (cons "material" (nth 3 r))
                                  (cons "shape" (nth 4 r))
                                  (cons "view" (Remote>>Agl:AssistantCol "QuickShape" "View" r))
                            )
                          )
                         (Remote>>Agl:AssistantRows "QuickShape")
                 )
           )
     )
    )
    ((= k "MATERIAL") (Remote>>Agl:AssistantMaterials nil))
    ((= k "HATCHPRESET")
     (list (cons "hatch_presets"
                 (mapcar '(lambda (r)
                            (list (cons "id" (car r))
                                  (cons "group" (nth 1 r))
                                  (cons "name" (nth 2 r))
                                  (cons "pattern" (nth 3 r))
                                  (cons "scale" (Remote>>Agl:AssistantNum (nth 4 r)))
                                  (cons "angle" (Remote>>Agl:AssistantNum (nth 6 r)))
                                  (cons "type" (Remote>>Agl:AssistantCol "HatchPreset" "Type" r))
                            )
                          )
                         (car (Remote>>Agl:MaterialBoth))
                 )
           )
     )
    )
    ((= k "LAYERKEY")
     (list (cons "layer_keys"
                 (mapcar '(lambda (r)
                            (list (cons "key" (car r))
                                  (cons "layer" (nth 1 r))
                                  (cons "color" (nth 2 r))
                                  (cons "linetype" (nth 3 r))
                                  (cons "lineweight" (nth 4 r))
                                  (cons "plot" (= "1" (nth 5 r)))
                                  (cons "description" (nth 6 r))
                            )
                          )
                         (Remote>>Agl:LayerKeyRead)
                 )
           )
     )
    )
    ((list (cons "error" (strcat "Unknown kind of presets: " k))))
  )
)

;;---------------------------=={ Actions }==-----------------------------;;

;;;  Give the material id (the first of args; "": take it off) to the objects of the handles of
;;;  args (the second), as Pst-MaterialAssign does: the hatches and closed curves only, the keys
;;;  of the tool that drew them dropped:
(defun Remote>>Agl:AssistantAssign (args / id m e done bad)
  (setq id (car args))
  (cond
    ((not (= 'STR (type id))) (list (cons "error" "material: give the id of a material (\"\" takes it off).")))
    ((and (/= "" id) (not (setq m (Remote>>Agl:AssistantFind id (cadr (Remote>>Agl:MaterialBoth))))))
     (list (cons "error" (strcat "No material " id ": list them with list_presets (kind materials).")))
    )
    (T
     (foreach h (cadr args)
       (if (and (= 'STR (type h))
                (setq e (handent h))
                (Remote>>Agl:MaterialTaggable-p e)
                (Remote>>Agl:MaterialTagPut e (list (cons "Material" (if m (car m) "")) '("Tool") '("Preset") '("Assembly") '("Layer") '("Role")))
           )
         (setq done (cons h done))
         (setq bad (cons h bad))
       )
     )
     (list (cons "material" (if m (car m) ""))
           (cons "changed" (reverse done))
           (cons "skipped" (reverse bad))
           (cons "note" (if bad "Skipped: not a hatch or a closed curve, or on a locked layer."))
     )
    )
  )
)

;;;  Hatch the closed curves of the handles of args (the second) with the Quick Draw preset id
;;;  (the first), as its method Select closed objects does: its material (the hatch preset of
;;;  its view), its hatch and its border, the curves kept as its outlines:
(defun Remote>>Agl:AssistantQuickDraw (args / err rec mat outs e mark made mt:tag mt:keepouts mt:legend mt:scale mt:origin)
  (cond
    ((setq err (Remote>>Agl:AssistantNeedQuickDraw)) (list (cons "error" err)))
    ((not (and (= 'STR (type (car args))) (setq rec (Agl:QuickDrawGet (car args)))))
     (list (cons "error" (strcat "No Quick Draw preset " (vl-princ-to-string (car args)) ": list them with list_presets (kind quick_draw).")))
    )
    ((not (setq mat (Remote>>Agl:MaterialGetAs (nth 3 rec) (nth *qd:view* rec))))
     (list (cons "error" (strcat "The material of the preset " (nth 2 rec) " no longer exists (" (nth 3 rec) ").")))
    )
    (T
     (foreach h (cadr args)
       (if (and (= 'STR (type h)) (setq e (handent h)) (entget e) (Remote>>Agl:MaterialClosed-p e))
         (setq outs (cons e outs))
       )
     )
     (if (not outs)
       (list (cons "error" "None of the objects is a closed polyline, circle, ellipse or spline: draw the outline first (create_entities, closed)."))
       (progn
         (setq mt:tag      (list (cons "Tool" "QuickDraw") (cons "Preset" (car rec)))
               mt:keepouts T
               mat         (Agl:QuickDrawMat mat rec)
               mark        (entlast)
         )
         (Agl:QuickDrawRecentAdd (car rec))
         (Remote>>Agl:MaterialHatch mat (reverse outs))
         (while (setq mark (if mark (entnext mark) (entnext)))
           (if (not (member (cdr (assoc 0 (entget mark))) '("ATTRIB" "VERTEX" "SEQEND")))
             (setq made (cons (cdr (assoc 5 (entget mark))) made))
           )
         )
         (list (cons "preset" (car rec))
               (cons "name" (nth 2 rec))
               (cons "material" (car mat))
               (cons "outlines" (length outs))
               (cons "made" (reverse made))
         )
       )
     )
    )
  )
)

;;-------------------------=={ Lineweights }==---------------------------;;

;;;  explain_lineweights: the text of AggioCad.Lineweights.dll for each handle
;;;  ((Agl:ScaledLineweights "Explain" handle), Explain.cs), the same any program running Lisp
;;;  can read:
(defun Remote>>Agl:AssistantLineweights (in / hs)
  (setq hs (Remote>>Agl:AssistantHandles in))
  (cond
    ((not Agl:ScaledLineweights)
     (list (cons "error" "Scaled lineweights is not loaded (AggioCad.Lineweights.dll): AutoCAD shows the lineweights itself."))
    )
    ((not hs) (list (cons "error" "Give the handles of the objects.")))
    ((list (cons "objects"
                 (mapcar '(lambda (h) (list (cons "handle" h) (cons "explanation" (Agl:ScaledLineweights "Explain" h)))) hs)
           )
     )
    )
  )
)

;;--------------------------=={ Regions }==------------------------------;;

;;;  The handles of the input of a tool: a list of strings, or a text "2F1,2F2" or "2F1 2F2":
(defun Remote>>Agl:AssistantHandles (in / v)
  (setq v (Remote>>Agl:AssistantIn "handles" in))
  (if (= 'STR (type v)) (setq v (Remote>>Agl:AssistantSplit (vl-string-translate "," " " v))))
  (vl-remove-if-not '(lambda (h) (and (= 'STR (type h)) (/= "" h))) (if (listp v) v))
)

;;;  The name of the layout of the space s of a tool ("current" or nil, "model", a layout),
;;;  "Model" for the model space, or (("error" . m)):
(defun Remote>>Agl:AssistantLayout (s / u)
  (cond
    ((or (not (= 'STR (type s))) (= "" s) (= "CURRENT" (strcase s)))
     (if (or (= 1 (getvar "TILEMODE")) (/= 1 (getvar "CVPORT"))) "Model" (getvar "CTAB"))
    )
    ((= "MODEL" (strcase s)) "Model")
    ((setq u (vl-some '(lambda (l) (if (= (strcase l) (strcase s)) l)) (layoutlist))) u)
    ((list (cons "error" (strcat "space: no layout named " s "."))))
  )
)

;;;  The bounding box of the entity e: (xmin ymin xmax ymax), nil when it has none:
(defun Remote>>Agl:AssistantBox (e / mn mx r)
  (setq r (vl-catch-all-apply 'vla-GetBoundingBox (list (vlax-ename->vla-object e) 'mn 'mx)))
  (if (not (vl-catch-all-error-p r))
    (progn
      (setq mn (vlax-safearray->list mn)
            mx (vlax-safearray->list mx)
      )
      (list (car mn) (cadr mn) (car mx) (cadr mx))
    )
  )
)

;;;  The area of the region e (a hatch, or a closed curve), nil when it is not one or its
;;;  area cannot be read; 'open for a curve that is not closed:
(defun Remote>>Agl:AssistantArea (e typ / a c)
  (cond
    ((= typ "HATCH")
     (if (not (vl-catch-all-error-p (setq a (vl-catch-all-apply 'vla-get-Area (list (vlax-ename->vla-object e)))))) a)
    )
    ((vl-catch-all-error-p (setq c (vl-catch-all-apply 'vlax-curve-isClosed (list e)))) 'open)
    ((not (or c (equal (vlax-curve-getStartPoint e) (vlax-curve-getEndPoint e) 1e-9))) 'open)
    ((not (vl-catch-all-error-p (setq a (vl-catch-all-apply 'vlax-curve-getArea (list e))))) a)
  )
)

;;;  The regions of a detail (get_materials): the hatches and closed curves of the handles of
;;;  in, else of the selection (AggioLabs:Selection, kept by the plugin), else of the space;
;;;  those with a material or a role unless untagged; a page of 200, their area in drawing
;;;  units and m2, the area of each material, and the data of their materials (in SI):
(defun Remote>>Agl:AssistantGetMaterials (in / hs sel sp from lay ents ss i w untagged offset m
                                               lst bymat total without e ed typ area tags mat role box r x ids res)
  (setq hs     (Remote>>Agl:AssistantHandles in)
        sp     (Remote>>Agl:AssistantIn "space" in)
        sel    (if (and (not hs) (not (= 'STR (type sp))) AggioLabs:Selection) (AggioLabs:Selection))
        w      (Remote>>Agl:AssistantIn "window" in)
        offset (fix (cond ((numberp (Remote>>Agl:AssistantIn "offset" in)) (Remote>>Agl:AssistantIn "offset" in)) (0)))
        m      (Remote>>Agl:MaterialUnitMetres)
  )
  (cond
    (hs (setq from "handles" ents (vl-remove nil (mapcar 'handent hs))))
    (sel (setq from "selection" ents (vl-remove nil (mapcar 'handent sel))))
    (T
     (setq from "space" lay (Remote>>Agl:AssistantLayout sp))
     (if (= 'STR (type lay))
       (if (setq ss (ssget "_X" (list (cons 0 *mt:tagtypes*) (cons 410 lay))))
         (repeat (setq i (sslength ss)) (setq ents (cons (ssname ss (setq i (1- i))) ents)))
       )
     )
    )
  )
  (setq untagged (if (assoc "untagged" in) (Remote>>Agl:AssistantIn "untagged" in) (/= from "space"))
        total    0
        without  0
  )
  (cond
    ((and lay (not (= 'STR (type lay)))) lay)
    ((and w (or (/= 4 (length w)) (vl-some '(lambda (v) (not (numberp v))) w)))
     (list (cons "error" "window: [xmin, ymin, xmax, ymax]"))
    )
    (T
     (foreach e ents
       (if (and (setq ed (entget e))
                (wcmatch (setq typ (cdr (assoc 0 ed))) *mt:tagtypes*)
                (/= 'open (setq area (Remote>>Agl:AssistantArea e typ)))
                (progn
                  (setq tags (Remote>>Agl:MaterialTags e)
                        mat  (Remote>>Agl:MaterialTag e "Material")
                        role (Remote>>Agl:MaterialTag e "Role")
                  )
                  T
                )
                (or untagged mat role)
                (or (not w)
                    (and (setq box (Remote>>Agl:AssistantBox e))
                         (not (or (< (nth 2 box) (min (nth 0 w) (nth 2 w))) (> (nth 0 box) (max (nth 0 w) (nth 2 w)))
                                  (< (nth 3 box) (min (nth 1 w) (nth 3 w))) (> (nth 1 box) (max (nth 1 w) (nth 3 w)))
                              )
                         )
                    )
                )
           )
         (progn
           (setq total (1+ total))
           (if (not (or mat role)) (setq without (1+ without)))
           (if (and mat area)
             (if (setq x (assoc mat bymat))
               (setq bymat (subst (cons mat (+ (cdr x) area)) x bymat))
               (setq bymat (cons (cons mat area) bymat))
             )
           )
           (if (and (> total offset) (< (length lst) 200))
             (setq r   (list (cons "handle" (cdr (assoc 5 ed)))
                             (cons "type" typ)
                             (cons "layer" (cdr (assoc 8 ed)))
                             (cons "material" mat)
                             (cons "area" area)
                             (cons "area_m2" (if area (* area m m)))
                             (cons "box" (cond (box) ((Remote>>Agl:AssistantBox e))))
                       )
                   r   (append r
                               (mapcar '(lambda (tg) (cons (strcase (car tg) T) (cdr tg)))
                                       (vl-remove-if '(lambda (tg) (member (strcase (car tg)) '("MATERIAL" "FORMAT"))) tags)
                               )
                       )
                   lst (cons r lst)
             )
           )
           (setq box nil)
         )
       )
     )
     (setq lst (reverse lst)
           ids (mapcar 'car bymat)
           res (list (cons "from" from)
                     (cons "count" total)
                     (cons "offset" offset)
                     (cons "next_offset" (if (< (+ offset (length lst)) total) (+ offset (length lst))))
                     (cons "metres_per_drawing_unit" m)
                     (cons "without_material" without)
                     (cons "area_by_material" (reverse bymat))
                     (cons "regions" lst)
                     (cons "note"
                           (cond
                             ((and (= 0 total) (= from "space")) "No hatch or closed curve of this space carries a material: give untagged true to list them all.")
                             ((= 0 total) "None of these objects is a hatch or a closed curve.")
                             ((> without 0) (strcat (itoa without) " of them carry no material: a simulation refuses them (Pst-MaterialAssign gives one, or dynalisp_action assign_material)."))
                           )
                     )
               )
     )
     (if ids
       (progn
         (setq x (vl-catch-all-apply 'Remote>>Agl:AssistantMaterials (list ids)))
         (append res
                 (if (vl-catch-all-error-p x)
                   (list (cons "materials" nil) (cons "materials_note" (strcat "The data of the materials could not be read: " (vl-catch-all-error-message x))))
                   (list (cons "materials" (cdr (assoc "materials" x))) (cons "material_units" (cdr (assoc "units" x))))
                 )
         )
       )
       res
     )
    )
  )
)

;;-------------------------=={ List presets }==--------------------------;;

;;  The kinds of list_presets: (kind call key), call the function and its argument:
(setq *agl:astkinds*
       '(("quick_draw" (Remote>>Agl:AssistantPresets '("QuickDraw")) "presets")
         ("quick_shape" (Remote>>Agl:AssistantPresets '("QuickShape")) "presets")
         ("materials" (Remote>>Agl:AssistantPresets '("Material")) "materials")
         ("hatch_presets" (Remote>>Agl:AssistantPresets '("HatchPreset")) "hatch_presets")
         ("layer_keys" (Remote>>Agl:AssistantPresets '("LayerKey")) "layer_keys")
         ("assemblies" (Remote>>Agl:AssistantAssemblies nil) "assemblies")
        )
)

;;;  The words of the text s (divided by spaces), in lower case:
(defun Remote>>Agl:AssistantWords (s)
  (Remote>>Agl:AssistantSplit (strcase s T))
)

;;;  The words of the text s, divided by spaces:
(defun Remote>>Agl:AssistantSplit (s / i res)
  (setq s (vl-string-trim " " s))
  (while (/= "" s)
    (if (setq i (vl-string-search " " s))
      (setq res (cons (substr s 1 i) res) s (vl-string-left-trim " " (substr s (1+ i))))
      (setq res (cons s res) s "")
    )
  )
  (reverse res)
)

;;;  The presets of a kind (list_presets), filtered by the words of search and by group, a
;;;  page of 200, with the groups of them all:
(defun Remote>>Agl:AssistantListPresets (in / kind k v all words grp hits offset page groups)
  (setq kind (strcase (vl-princ-to-string (Remote>>Agl:AssistantIn "kind" in)) T))
  (cond
    ((not (setq k (assoc kind *agl:astkinds*)))
     (list (cons "error" "kind: quick_draw, quick_shape, materials, hatch_presets, layer_keys or assemblies."))
    )
    ((assoc "error" (setq v (eval (cadr k)))) v)
    (T
     (setq all    (cdr (assoc (caddr k) v))
           words  (if (= 'STR (type (Remote>>Agl:AssistantIn "search" in))) (Remote>>Agl:AssistantWords (Remote>>Agl:AssistantIn "search" in)))
           grp    (Remote>>Agl:AssistantIn "group" in)
           offset (fix (cond ((numberp (Remote>>Agl:AssistantIn "offset" in)) (Remote>>Agl:AssistantIn "offset" in)) (0)))
     )
     (foreach x all
       (if (and (= 'STR (type (cdr (assoc "group" x)))) (/= "" (cdr (assoc "group" x))) (not (member (cdr (assoc "group" x)) groups)))
         (setq groups (cons (cdr (assoc "group" x)) groups))
       )
       (if (and (or (not (= 'STR (type grp))) (= "" grp) (= (strcase grp) (strcase (vl-princ-to-string (cdr (assoc "group" x))))))
                (or (not words)
                    ((lambda (txt) (vl-every '(lambda (wd) (vl-string-search wd txt)) words))
                      (strcase (apply 'strcat (mapcar '(lambda (p) (if (= 'STR (type (cdr p))) (strcat (cdr p) " ") "")) x)) T)
                    )
                )
           )
         (setq hits (cons x hits))
       )
     )
     (setq hits (reverse hits)
           page (if (< offset (length hits)) (Remote>>Agl:AssistantTake (Remote>>Agl:AssistantDrop hits offset) 200))
     )
     (append (list (cons "kind" kind)
                   (cons "count" (length hits))
                   (cons "offset" offset)
                   (cons "next_offset" (if (< (+ offset (length page)) (length hits)) (+ offset (length page))))
                   (cons "groups" (reverse groups))
                   (cons (caddr k) page)
             )
             (if (assoc "units" v) (list (assoc "units" v)))
     )
    )
  )
)

;;;  The list lst without its first n items, and its first n items:
(defun Remote>>Agl:AssistantDrop (lst n)
  (repeat n (setq lst (cdr lst)))
  lst
)

;;;  Return the first n items of the list lst.
(defun Remote>>Agl:AssistantTake (lst n / res)
  (while (and lst (> n 0)) (setq res (cons (car lst) res) lst (cdr lst) n (1- n)))
  (reverse res)
)

;;--------------------------=={ Announce }==-----------------------------;;

;;;  Tell the Assistant (its plugin loaded: AggioLabs:Extension defined) that DynALisp adds its
;;;  tools, with them and its instructions; quietly nothing without it. DynALisp has no command
;;;  of the Assistant: a plugin loaded after this drawing gets the tools in the next one.
(defun Remote>>Agl:AssistantAnnounce ()
  (if AggioLabs:Extension
    (vl-catch-all-apply
      'AggioLabs:Extension
      (list "dynalisp" "Remote>>Agl:AssistantCall" (Remote>>Agl:AssistantTools nil) (Remote>>Agl:AssistantPrompt nil))
    )
  )
)
(Remote>>Agl:AssistantAnnounce)

(princ)
