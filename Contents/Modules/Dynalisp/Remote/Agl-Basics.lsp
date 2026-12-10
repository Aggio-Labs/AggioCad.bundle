;; Agl-Basics - the subfunctions of Lee Mac that the AggioCad host uses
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

;;  The functions of Lee Mac (http://www.lee-mac.com, who keeps all the credit for them)
;;  that the AggioCad host uses, copied as they are from Modules\LeeMac\Remote\LM-Sub.lsp
;;  under the prefix Agl:LM: (the lists and texts, the CSV files, a selection, a folder
;;  picked): the host never calls a function of a module (Conventions\Modules.md), and the
;;  Dynalisp module keeps its own copy of those it uses (Remote\Dyl-Basics.lsp). A function
;;  changed here is changed in LM-Sub.lsp and Dyl-Basics.lsp too. A file of the host until
;;  step 4 of the split moves it out of the module (HOST_IN_MODULE of Boundary.py); loads
;;  before the Dyl- files of the folder, Dyl-LayerPhase.lsp reads Phase.csv with them.

(defun Agl:LM:lst->str (lst del) 
  (if (cdr lst) 
    (strcat (car lst) del (Agl:LM:lst->str (cdr lst) del))
    (car lst)
  )
)

(defun Agl:LM:str->lst (str del / len lst pos) 
  (setq len (1+ (strlen del)))
  (while (setq pos (vl-string-search del str)) 
    (setq lst (cons (substr str 1 pos) lst)
          str (substr str (+ pos len))
    )
  )
  (reverse (cons str lst))
)

(defun Agl:LM:sublst (lst idx len / rtn) 
  (setq len (if len (min len (- (length lst) idx)) (- (length lst) idx))
        idx (+ idx len)
  )
  (repeat len (setq rtn (cons (nth (setq idx (1- idx)) lst) rtn)))
)

(defun Agl:LM:csv->lst (str sep pos / s) 
  (cond 
    ((not (setq pos (vl-string-search sep str pos)))
     (if (wcmatch str "\"*\"") 
       (list (Agl:LM:csv-replacequotes (substr str 2 (- (strlen str) 2))))
       (list str)
     )
    )
    ((or (wcmatch (setq s (substr str 1 pos)) "\"*[~\"]") 
         (and (wcmatch s "~*[~\"]*") (= 1 (logand 1 pos)))
     )
     (Agl:LM:csv->lst str sep (+ pos 2))
    )
    ((wcmatch s "\"*\"")
     (cons 
       (Agl:LM:csv-replacequotes (substr str 2 (- pos 2)))
       (Agl:LM:csv->lst (substr str (+ pos 2)) sep 0)
     )
    )
    ((cons s (Agl:LM:csv->lst (substr str (+ pos 2)) sep 0)))
  )
)

(defun Agl:LM:csv-replacequotes (str / pos) 
  (setq pos 0)
  (while (setq pos (vl-string-search "\"\"" str pos)) 
    (setq str (vl-string-subst "\"" "\"\"" str pos)
          pos (1+ pos)
    )
  )
  str
)

(defun Agl:LM:lst->csv (lst sep) 
  (if (cdr lst) 
    (strcat (Agl:LM:csv-addquotes (car lst) sep) sep (Agl:LM:lst->csv (cdr lst) sep))
    (Agl:LM:csv-addquotes (car lst) sep)
  )
)

(defun Agl:LM:csv-addquotes (str sep / pos) 
  (cond 
    ((wcmatch str (strcat "*[`" sep "\"]*"))
     (setq pos 0)
     (while (setq pos (vl-string-position 34 str pos)) 
       (setq str (vl-string-subst "\"\"" "\"" str pos)
             pos (+ pos 2)
       )
     )
     (strcat "\"" str "\"")
    )
    (str)
  )
)

(defun Agl:LM:writecsv (lst csv / des sep) 
  (if (setq des (open csv "w")) 
    (progn 
      (setq sep (cond ((vl-registry-read "HKEY_CURRENT_USER\\Control Panel\\International" "sList")) (",")))
      (foreach row lst (write-line (Agl:LM:lst->csv row sep) des))
      (close des)
      t
    )
  )
)

(defun Agl:LM:ss->ent (ss / i l) 
  (if ss 
    (repeat (setq i (sslength ss)) 
      (setq l (cons (ssname ss (setq i (1- i))) l))
    )
  )
)

(defun Agl:LM:browseforfolder (msg dir bit / err fld pth shl slf) 
  (setq err (vl-catch-all-apply 
              (function 
                (lambda (/ app hwd) 
                  (if 
                    (setq app (vlax-get-acad-object)
                          shl (vla-getinterfaceobject app "shell.application")
                          hwd (vl-catch-all-apply 'vla-get-hwnd (list app))
                          fld (vlax-invoke-method shl 
                                                  'browseforfolder
                                                  (if (vl-catch-all-error-p hwd) 0 hwd)
                                                  msg
                                                  bit
                                                  dir
                              )
                    )
                    (setq slf (vlax-get-property fld 'self)
                          pth (vlax-get-property slf 'path)
                          pth (vl-string-right-trim "\\" 
                                                    (vl-string-translate "/" "\\" pth)
                              )
                    )
                  )
                )
              )
            )
  )
  (if slf (vlax-release-object slf))
  (if fld (vlax-release-object fld))
  (if shl (vlax-release-object shl))
  (if (vl-catch-all-error-p err) 
    (prompt (vl-catch-all-error-message err))
    pth
  )
)

(princ)
