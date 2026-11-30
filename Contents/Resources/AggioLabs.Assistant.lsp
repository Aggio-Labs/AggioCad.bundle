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
;;  callable by vl-acad-defun for Application.Invoke (Installer\Assistant\AutoCAD\Lisp.cs):
;;  run_lisp (AggioLabs:Eval) and the calls of the extensions (AggioLabs:Call).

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

;;  The call (fn op args) of an extension (Installer\Assistant\AutoCAD\Extensions.cs): fn the
;;  name of its function (a string, "Remote>>Dyl:AssistantCall"), op the call, args the text
;;  of its arguments as AutoLISP reads them, a list of pairs for an object
;;  ((("kind" . "quick_draw"))): the plugin cannot give AutoLISP a dotted pair inside the
;;  arguments of Application.Invoke. The answer of fn, or (("error" . message)):
(defun AggioLabs:Call (fn op args / f a r)
  (cond
    ((not (and (= 'STR (type fn))
               (not (vl-catch-all-error-p (setq f (vl-catch-all-apply 'read (list fn)))))
               (= 'SYM (type f))
               (member (type (eval f)) '(SUBR USUBR EXRXSUBR))
          )
     )
     (list (cons "error" (strcat "The function " (vl-princ-to-string fn) " is not defined in this drawing.")))
    )
    ((vl-catch-all-error-p (setq a (vl-catch-all-apply 'read (list (if (= 'STR (type args)) args "nil")))))
     (list (cons "error" (strcat "AutoLISP could not read the arguments: " (vl-catch-all-error-message a))))
    )
    ((vl-catch-all-error-p (setq r (vl-catch-all-apply f (list op a))))
     (list (cons "error" (strcat "Lisp error: " (vl-catch-all-error-message r))))
    )
    (r)
  )
)
(vl-acad-defun 'AggioLabs:Call)

(princ)
