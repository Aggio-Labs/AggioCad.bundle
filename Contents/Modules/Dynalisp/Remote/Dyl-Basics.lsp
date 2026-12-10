;; Dyl-Basics - the subfunctions of Lee Mac that the Dynalisp module uses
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
;;  that the Dynalisp module uses, copied as they are from Modules\LeeMac\Remote\LM-Sub.lsp:
;;  the lists and texts, a line of a CSV file. The library modules (LeeMac, gileCAD) are
;;  loaded only once an App of another module needs them (Agl:LibsLoad in AggioCad.mnl), so
;;  the Dynalisp module never relies on them. LM-Sub.lsp, loaded then, defines the same
;;  functions again, the same code. A function changed here is changed in LM-Sub.lsp too.
;;  The host has its own copy, under Agl:LM: (Remote\Agl-Basics.lsp, until it leaves the
;;  module): a module function is never called by the host.

(defun Remote>>LM:lst->str (lst del) 
  (if (cdr lst) 
    (strcat (car lst) del (Remote>>LM:lst->str (cdr lst) del))
    (car lst)
  )
)

(defun Remote>>LM:str->lst (str del / len lst pos) 
  (setq len (1+ (strlen del)))
  (while (setq pos (vl-string-search del str)) 
    (setq lst (cons (substr str 1 pos) lst)
          str (substr str (+ pos len))
    )
  )
  (reverse (cons str lst))
)

(defun Remote>>LM:csv->lst (str sep pos / s) 
  (cond 
    ((not (setq pos (vl-string-search sep str pos)))
     (if (wcmatch str "\"*\"") 
       (list (Remote>>LM:csv-replacequotes (substr str 2 (- (strlen str) 2))))
       (list str)
     )
    )
    ((or (wcmatch (setq s (substr str 1 pos)) "\"*[~\"]") 
         (and (wcmatch s "~*[~\"]*") (= 1 (logand 1 pos)))
     )
     (Remote>>LM:csv->lst str sep (+ pos 2))
    )
    ((wcmatch s "\"*\"")
     (cons 
       (Remote>>LM:csv-replacequotes (substr str 2 (- pos 2)))
       (Remote>>LM:csv->lst (substr str (+ pos 2)) sep 0)
     )
    )
    ((cons s (Remote>>LM:csv->lst (substr str (+ pos 2)) sep 0)))
  )
)

(defun Remote>>LM:csv-replacequotes (str / pos) 
  (setq pos 0)
  (while (setq pos (vl-string-search "\"\"" str pos)) 
    (setq str (vl-string-subst "\"" "\"\"" str pos)
          pos (1+ pos)
    )
  )
  str
)

(princ)
