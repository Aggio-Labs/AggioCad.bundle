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
;;  before the Dyl- files of the folder, Agl-LayerPhase.lsp reads Phase.csv with them.

;;; List to String (Recursive) -  Lee Mac
;;; Concatenates each string in a supplied list, separated by a given delimiter
;;; lst - [lst] List of strings to concatenate
;;; del - [str] Delimiter string to separate each item
(defun Agl:LM:lst->str (lst del)
  (if (cdr lst)
    (strcat (car lst) del (Agl:LM:lst->str (cdr lst) del))
    (car lst)
  )
)

;;; String to List  -  Lee Mac
;;; Separates a string using a given delimiter
;;; str - [str] String to process
;;; del - [str] Delimiter by which to separate the string
;;; Returns: [lst] List of strings
;;;  Iterative
(defun Agl:LM:str->lst (str del / len lst pos)
  (setq len (1+ (strlen del)))
  (while (setq pos (vl-string-search del str))
    (setq lst (cons (substr str 1 pos) lst)
          str (substr str (+ pos len))
    )
  )
  (reverse (cons str lst))
)

;;; Sublst  -  Lee Mac
;;; The list analog of the substr function
;;; lst - [lst] List from which sublist is to be returned
;;; idx - [int] Zero-based index at which to start the sublist
;;; len - [int] Length of the sublist or nil to return all items following idx
;;;  Iterative
(defun Agl:LM:sublst (lst idx len / rtn)
  (setq len (if len (min len (- (length lst) idx)) (- (length lst) idx))
        idx (+ idx len)
  )
  (repeat len (setq rtn (cons (nth (setq idx (1- idx)) lst) rtn)))
)

;;; CSV -> List  -  Lee Mac
;;; Parses a line from a CSV file into a list of cell values.
;;; str - [str] string read from CSV file
;;; sep - [str] CSV separator token
;;; pos - [int] initial position index (always zero)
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

;;; CSV Replace Quotes  -  Lee Mac (a helper of CSV -> List)
;;; Replaces each pair of double quotes of a CSV cell by one.
;;; str - [str] the text of the cell, without its outer quotes
(defun Agl:LM:csv-replacequotes (str / pos)
  (setq pos 0)
  (while (setq pos (vl-string-search "\"\"" str pos))
    (setq str (vl-string-subst "\"" "\"\"" str pos)
          pos (1+ pos)
    )
  )
  str
)

;;; List -> CSV  -  Lee Mac
;;; Concatenates a row of cell values to be written to a CSV file.
;;; lst - [lst] list containing row of CSV cell values
;;; sep - [str] CSV separator token
(defun Agl:LM:lst->csv (lst sep)
  (if (cdr lst)
    (strcat (Agl:LM:csv-addquotes (car lst) sep) sep (Agl:LM:lst->csv (cdr lst) sep))
    (Agl:LM:csv-addquotes (car lst) sep)
  )
)

;;; CSV Add Quotes  -  Lee Mac (a helper of List -> CSV)
;;; Quotes a cell value that holds the separator or a quote, its quotes doubled.
;;; str - [str] the cell value
;;; sep - [str] CSV separator token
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

;;; Write CSV  -  Lee Mac
;;; Writes a matrix list of cell values to a CSV file.
;;; lst - [lst] list of lists, sublist is row of cell values
;;; csv - [str] filename of CSV file to write
;;; Returns T if successful, else nil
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

;;;
;;;  Converts a SelectionSet to a list of Entities             ;;
;;; ------------------------------------------------------------;;
;;;  Author: Lee Mac, Copyright © 2011 - www.lee-mac.com       ;;
;;; ------------------------------------------------------------;;
;;;  Arguments:                                                ;;
;;;  ss - Valid SelectionSet (Pickset)                         ;;
;;; ------------------------------------------------------------;;
;;;  Returns:  List of Entity names, else nil                  ;;
;;; ------------------------------------------------------------;;
(defun Agl:LM:ss->ent (ss / i l)
  (if ss
    (repeat (setq i (sslength ss))
      (setq l (cons (ssname ss (setq i (1- i))) l))
    )
  )
)

;;; Browse for Folder  -  Lee Mac
;;; Displays a dialog prompting the user to select a folder.
;;; msg - [str] message to display at top of dialog
;;; dir - [str] [optional] root directory (or nil)
;;; bit - [int] bit-coded flag specifying dialog display settings
;;; Returns: [str] Selected folder filepath, else nil.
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
