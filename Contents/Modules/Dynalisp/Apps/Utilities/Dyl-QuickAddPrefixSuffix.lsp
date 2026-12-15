;; QuickAddPrefixSuffix - Toggle a prefix (diameter, plus-minus, MAX, TYP...) on a dimension text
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


;///////////////////////////////////////////////////////////////////////////
;                        Directly Related Functions
;///////////////////////////////////////////////////////////////////////////


;;; Toggles the prefix *val of its caller, a Pst-Dimension* command (its local), on the
;;; text of the dimension picked.
(defun Dyl:UtilDimText (/ *ent:nam *ent:prp *ent:str *new)
  (setq *ent:nam (entsel "\nSelect dimension:"))
  (setq *ent:prp (entget (car *ent:nam)))
  (setq *ent:str (cdr (assoc 1 *ent:prp)))
  (if (= nil (wcmatch *ent:str (strcat "*" *val "*")))
    (progn
      (if (= T (wcmatch *ent:str "*<>*"))
        (progn
          (setq *new (vl-string-subst (strcat *val "<>") "<>" *ent:str))
          (setq *ent:prp (subst (cons 1 *new) (assoc 1 *ent:prp) *ent:prp))
          (entmod *ent:prp)
        )
        (progn
          (if (= T (wcmatch *ent:str ""))
            (progn
              (setq *new (strcat *val "<>"))
              (setq *ent:prp (subst (cons 1 *new) (assoc 1 *ent:prp) *ent:prp))
              (entmod *ent:prp)
            )
          )
        )
      )
    )
    (progn
      (if (= *ent:str (strcat *val "<>"))
        (progn
          (setq *new "")
          (setq *ent:prp (subst (cons 1 *new) (assoc 1 *ent:prp) *ent:prp))
          (entmod *ent:prp)
        )
        (progn
          (setq *new (vl-string-subst "<>" (strcat *val "<>") *ent:str))
          (setq *ent:prp (subst (cons 1 *new) (assoc 1 *ent:prp) *ent:prp))
          (entmod *ent:prp)
        )
      )
    )
  )
  (princ)
)


;///////////////////////////////////////////////////////////////////////////
;                         Externally defined commands
;///////////////////////////////////////////////////////////////////////////


;;  The presets are the child commands Pst-* below, run by their aliases or
;;  picked in the Dyl-QuickAddPrefixSuffix dialog (Agl:ChildPicker).

;;; Quick Add Prefix / Suffix
;;; Lists the dimension text presets with their aliases and applies the one picked.
(defun c:Dyl-QuickAddPrefixSuffix ()
  (Agl:ChildPicker "Dyl-QuickAddPrefixSuffix.lsp" "Quick Add Prefix / Suffix" "Double-click a dimension text (or OK), then select the dimension." '*qa:last*)
)

;;; Dimension Text Plus-Minus
;;; Toggles the plus-minus prefix on the text of the selected dimension.
(defun c:Pst-DimensionTextPlusMinus (/ *typ *val)
  (setq *typ "prefix"
        *val "± "
  )
  (Dyl:UtilDimText)
)

;;; Dimension Text Diameter
;;; Toggles the diameter prefix on the text of the selected dimension.
(defun c:Pst-DimensionTextDiameter (/ *typ *val)
  (setq *typ "prefix"
        *val "%%c"
  )
  (Dyl:UtilDimText)
)

;;; Dimension Text Maximum
;;; Toggles the max. prefix on the text of the selected dimension.
(defun c:Pst-DimensionTextMaximum (/ *typ *val)
  (setq *typ "prefix"
        *val "max. "
  )
  (Dyl:UtilDimText)
)

;;; Dimension Text Minimum
;;; Toggles the min. prefix on the text of the selected dimension.
(defun c:Pst-DimensionTextMinimum (/ *typ *val)
  (setq *typ "prefix"
        *val "min. "
  )
  (Dyl:UtilDimText)
)

;;; Dimension Text Typical
;;; Toggles the (TYP) suffix on the text of the selected dimension.
(defun c:Pst-DimensionTextTypical (/ *typ *val)
  (setq *typ "sufix"
        *val " (TYP)"
  )
  (Dyl:UtilDimText)
)

;;; Dimension Text OB
;;; Toggles the (OB) suffix on the text of the selected dimension.
(defun c:Pst-DimensionTextOB (/ *typ *val)
  (setq *typ "sufix"
        *val " (OB)"
  )
  (Dyl:UtilDimText)
)

;;; Dimension Text OL
;;; Toggles the (OL) suffix on the text of the selected dimension.
(defun c:Pst-DimensionTextOL (/ *typ *val)
  (setq *typ "sufix"
        *val " (OL)"
  )
  (Dyl:UtilDimText)
)
