;; AggioLabs.Assistant.lsp - the Lisp side of the Assistant itself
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

;;  Loaded in each drawing with the plugin of the Assistant (PackageContents.xml, the component
;;  Assistant (Lisp)), with or without DynALisp: what the plugin cannot do in .NET, made
;;  callable by vl-acad-defun for Application.Invoke (Installer\Assistant\AutoCAD\Lisp.cs).

;;  The value of the AutoLISP code (a string of one or more expressions) of the tool run_lisp,
;;  run by the plugin in the command context of the drawing, once the user turned on Allow
;;  Lisp and approved this code on its card: (("value" . text)), the value as AutoLISP prints
;;  it, or (("error" . message)):
(defun AggioLabs:Eval (code / r)
  (cond
    ((not (= 'STR (type code))) (list (cons "error" "code: give the AutoLISP code.")))
    ((vl-catch-all-error-p (setq r (vl-catch-all-apply 'read (list (strcat "(progn " code "\n)")))))
     (list (cons "error" (strcat "AutoLISP could not read the code: " (vl-catch-all-error-message r))))
    )
    ((vl-catch-all-error-p (setq r (vl-catch-all-apply 'eval (list r))))
     (list (cons "error" (strcat "AutoLISP error: " (vl-catch-all-error-message r))))
    )
    ((list (cons "value" (vl-prin1-to-string r))))
  )
)
(vl-acad-defun 'AggioLabs:Eval)

(princ)
