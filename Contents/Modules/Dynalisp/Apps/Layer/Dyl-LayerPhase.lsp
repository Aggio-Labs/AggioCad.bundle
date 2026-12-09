;; LayerPhase - Monitor and switch the active phase of the drawing, and auto-phase new objects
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

;;  The phases themselves (active phase, phase layers) are in
;;  Modules\Dynalisp\Remote\Dyl-LayerPhase.lsp, loaded at startup, and auto-phase is done by
;;  the reactors of DynALisp.Windows.dll (Installer\Windows\Reactors.cs, while the DynALisp
;;  reactors are on, see Dyl-Settings), so that it works in every drawing without running a
;;  command first.

;;-------------------------=={ Phases }==------------------------;;

;;  Phase of a layer name for the dialog: its phase code, "" when it is not phased:
(defun ph:of (lay codes)
  (cond ((Remote>>Dyl:PhaseOf lay codes)) (""))
)

;;  Phases of the drawing: ((code description layers objects visibility) ...), code "" being
;;  the unphased layers. visibility: "Shown", "Hidden", "Partial" or "-" (no layer).
(defun ph:stats (codes / tbl rec pha on cnt ss all)
  (setq tbl (mapcar '(lambda (c) (list (car c) 0 0)) codes))
  (while (setq rec (tblnext "LAYER" (not rec)))
    (if (setq cnt (assoc (setq pha (ph:of (cdr (assoc 2 rec)) codes)) tbl))
      (setq on  (and (< 0 (cdr (assoc 62 rec))) (= 0 (logand 1 (cdr (assoc 70 rec)))))
            tbl (subst (list pha (1+ (cadr cnt)) (+ (caddr cnt) (if on 1 0))) cnt tbl)
      )
    )
  )
  (setq tbl (mapcar '(lambda (c / n)
                       (setq n (assoc (car c) tbl))
                       (list (car c)
                             (cadr c)
                             (cadr n)
                             (if
                               (and (/= "" (car c))
                                    (< 0 (cadr n))
                                    (setq ss (ssget "_X" (list (cons 8 (strcat "*?-" (car c))))))
                               )
                               (sslength ss)
                               0
                             )
                             (cond
                               ((= 0 (cadr n)) "-")
                               ((= (cadr n) (caddr n)) "Shown")
                               ((= 0 (caddr n)) "Hidden")
                               ("Partial")
                             )
                       )
                     )
                    codes
            )
        ;;  Unphased objects: every object of the drawing less the phased ones:
        all (if (setq ss (ssget "_X")) (sslength ss) 0)
  )
  (mapcar '(lambda (r)
             (if (= "" (car r))
               (Remote>>Dyl:ListSubst r 3 (max 0 (- all (apply '+ (mapcar 'cadddr tbl)))))
               r
             )
           )
          tbl
  )
)

;;  Show (T) or hide (nil) the layers of the phases in the list sel ("" for the unphased
;;  layers), xref layers included. Hidden layers are turned off and frozen (the current
;;  layer is only turned off):
(defun ph:show (sel show codes / cur)
  (setq cur (strcase (getvar "CLAYER")))
  (vlax-for l (vla-get-Layers (vla-get-ActiveDocument (vlax-get-acad-object)))
    (if (member (ph:of (vla-get-Name l) codes) sel)
      (if show
        (progn
          (vla-put-LayerOn l :vlax-true)
          (vl-catch-all-apply 'vla-put-Freeze (list l :vlax-false))
        )
        (progn
          (vla-put-LayerOn l :vlax-false)
          (if (/= cur (strcase (vla-get-Name l))) (vl-catch-all-apply 'vla-put-Freeze (list l :vlax-true)))
        )
      )
    )
  )
)

;;  Phases switched by Pst-PhaseNext: existing, demolition, new and future work, then the
;;  other phases that have layers in the drawing:
(defun ph:cycle (codes / rec pha lst)
  (setq lst '("E" "D" "N" "F"))
  (while (setq rec (tblnext "LAYER" (not rec)))
    (if (and (setq pha (Remote>>Dyl:PhaseOf (cdr (assoc 2 rec)) codes)) (not (member pha lst)))
      (setq lst (cons pha lst))
    )
  )
  (vl-remove-if-not '(lambda (c) (member c lst)) (mapcar 'car codes))
)

;;  Set the active phase, given by its code (nil: no phase):
(defun ph:switch (code)
  (Remote>>Dyl:PhaseSet code)
  (princ)
)

;;-------------------------=={ Window }==------------------------;;

;;  The window is Res\Dyl-LayerPhase.xaml. The functions below run inside c:Dyl-LayerPhase
;;  and use its local variables: ph:codes (phases of Phase.csv, after ("" "Unphased") for the
;;  unphased layers), ph:sel (codes of the selected phases), ph:stat (phases of the drawing,
;;  see ph:stats).

;;  The values of the window: the active phase, the phases of the drawing, those selected:
(defun ph:winvals (/ code sel i)
  (setq code    (Remote>>Dyl:PhaseGet)
        ph:stat (ph:stats ph:codes)
  )
  (foreach c ph:sel
    (if (setq i (vl-position (assoc c ph:codes) ph:codes)) (setq sel (cons (itoa i) sel)))
  )
  (list (cons "act"
              (strcat "Active phase: "
                      (if code (strcat code " - " (Remote>>Dyl:PhaseName code)) "none")
                      "      Current layer: "
                      (getvar "CLAYER")
              )
        )
        (cons "lst/list"
              (mapcar '(lambda (r)
                         (strcat (if (= (cond (code) ("")) (car r)) "> " "   ")
                                 (car r)
                                 "\t"
                                 (nth 1 r)
                                 "\t"
                                 (itoa (nth 2 r))
                                 "\t"
                                 (itoa (nth 3 r))
                                 "\t"
                                 (nth 4 r)
                         )
                       )
                      ph:stat
              )
        )
        (cons "lst" (cond ((Remote>>LM:lst->str (reverse sel) " ")) ("")))
  )
)

;;  Codes of the phases at the indexes str ("0 3") of the list:
(defun ph:winsel (str)
  (mapcar '(lambda (i) (car (nth i ph:codes))) (read (strcat "(" (cond (str) ("")) ")")))
)

;;  Show ('show), hide ('hide) or isolate ('only) the selected phases:
(defun ph:winshow (mode)
  (cond
    ((= 'only mode)
     ;;  The other phases are hidden, never the unphased layers (shown when Unphased is selected):
     (ph:show (vl-remove-if '(lambda (c) (or (= "" c) (member c ph:sel))) (mapcar 'car ph:codes)) nil ph:codes)
     (ph:show ph:sel t ph:codes)
    )
    ((ph:show ph:sel (= 'show mode) ph:codes))
  )
  (vl-catch-all-apply 'vla-Regen (list (vla-get-ActiveDocument (vlax-get-acad-object)) acAllViewports))
)

;;-------------------------=={ Commands }==------------------------;;

;;  The child commands Pst-Phase* below switch the active phase in one go, run by their
;;  aliases (PH-E, PH-N...).

;; Layer Phase
;; Lists the phases of the drawing to set the active phase and show or hide them.

(defun c:Dyl-LayerPhase (/ ph:codes ph:sel ph:stat res sta)
  (setq ph:codes (cons '("" "Unphased") (Remote>>Dyl:PhaseList))
        ph:sel   (list (cond ((Remote>>Dyl:PhaseGet)) ("")))
        sta      2
  )
  ;;  Each button changes the drawing: it closes the window, the Lisp does it, and the window
  ;;  shows again on the phases selected:
  (while (and sta (< 1 sta))
    (setq res (Dyl:WinShow "Dyl-LayerPhase.xaml" (ph:winvals))
          sta (car res)
    )
    (if (and sta (< 1 sta)) (setq ph:sel (ph:winsel (cdr (assoc "lst" (cdr res))))))
    (cond
      ((= 3 sta) (Remote>>Dyl:LayerKeyDialog nil))
      ;;  Double-click: the phase clicked, Unphased ("") clears the active phase:
      ((= 4 sta) (if ph:sel (ph:switch (if (/= "" (car ph:sel)) (car ph:sel)))))
      ((= 5 sta) (ph:winshow 'show))
      ((= 6 sta) (ph:winshow 'hide))
      ((= 7 sta) (ph:winshow 'only))
    )
  )
  (princ)
)

;; Phase Existing
;; Sets existing to remain (E) as the active phase: new objects and phased layer keys go to the -E layers.

(defun c:Pst-PhaseExisting () (ph:switch "E"))

;; Phase Demolition
;; Sets existing to demolish (D) as the active phase: new objects and phased layer keys go to the -D layers.

(defun c:Pst-PhaseDemolition () (ph:switch "D"))

;; Phase New Work
;; Sets new work (N) as the active phase: new objects and phased layer keys go to the -N layers.

(defun c:Pst-PhaseNewWork () (ph:switch "N"))

;; Phase Future Work
;; Sets future work (F) as the active phase: new objects and phased layer keys go to the -F layers.

(defun c:Pst-PhaseFutureWork () (ph:switch "F"))

;; Phase Temporary Work
;; Sets temporary work (T) as the active phase: new objects and phased layer keys go to the -T layers.

(defun c:Pst-PhaseTemporaryWork () (ph:switch "T"))

;; Phase None
;; Clears the active phase: phased layer keys give their layer without phase and auto-phase does nothing.

(defun c:Pst-PhaseNone () (ph:switch nil))

;; Phase Next
;; Switches to the next phase: existing, demolition, new and future work, then the other phases used in the drawing.

(defun c:Pst-PhaseNext (/ codes lst)
  (setq codes (Remote>>Dyl:PhaseList)
        lst   (ph:cycle codes)
  )
  (ph:switch (cond ((cadr (member (Remote>>Dyl:PhaseGet) lst))) ((car lst))))
)

;; Phase Auto Toggle
;; Turns auto-phase on or off in every drawing: objects created by a command go to the active phase.

(defun c:Pst-PhaseAutoToggle ()
  (Remote>>Dyl:PhaseAutoSet (not (Remote>>Dyl:PhaseAuto-p)))
  (princ)
)

(princ)
