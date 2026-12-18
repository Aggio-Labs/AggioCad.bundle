;; DataLinks - Find and clean up the Excel data links of a drawing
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

;;  A data link (DATALINK object of the ACAD_DATALINK dictionary) connects tables
;;  to an Excel file. Links are left behind when their tables are erased or
;;  copied from another drawing, and links to a missing file slow down
;;  DATALINKUPDATE (and the DATALINKS step of the Prep Suite).
;;
;;  A link is "used" when a table of the drawing points to it, or when the link
;;  lists a table (or table content) that still exists as one of its users.
;;  Both checks are made so that a link is never reported unused by mistake.
;;  The tables themselves are never modified or deleted.
;;
;;  A link record is a list:
;;  (name ename status tables file connection)
;;  status: "OK", "Missing file" or "No source", tables: enames of the tables using it.

;;-------------------------=={ Functions }==------------------------;;

;;;  Data links of the drawing: ((name ename) ...) sorted by name:
(defun Dyl:DataLinkList (/ dict name lst)
  (if (setq dict (dictsearch (namedobjdict) "ACAD_DATALINK"))
    (foreach x dict
      (cond
        ((= 3 (car x)) (setq name (cdr x)))
        ((and name (member (car x) '(350 360)))
         (setq lst  (cons (list name (cdr x)) lst)
               name nil
         )
        )
      )
    )
  )
  (vl-sort lst '(lambda (a b) (< (strcase (car a)) (strcase (car b)))))
)

;;;  Source file of a link, from its connection string ("C:\...\Book.xlsx!Sheet1!A1:D9"):
(defun Dyl:DataLinkFile (ed / str pos)
  (if (and (setq str (cdr (assoc 302 ed))) (/= "" str))
    (substr str 1 (if (setq pos (vl-string-search "!" str)) pos (strlen str)))
  )
)

;;;  Full path of a source file when it exists (a relative path is relative to the drawing):
(defun Dyl:DataLinkFound (fil)
  (cond
    ((findfile fil))
    ((not (wcmatch fil "?:*,\\\\*"))
     (findfile (strcat (getvar "DWGPREFIX") (if (wcmatch fil "`.\\*") (substr fil 3) fil)))
    )
  )
)

;;;  Add val to the list of key in an association list ((key val ...) ...):
(defun Dyl:DataLinkAdd (key val lst / itm)
  (cond
    ((not (setq itm (assoc key lst))) (cons (list key val) lst))
    ((member val (cdr itm)) lst)
    ((subst (append itm (list val)) itm lst))
  )
)

;;;  Data links (among ens) a table points to, directly or through its TABLECONTENT objects:
(defun Dyl:DataLinkPtrs (tbl ens / res)
  (foreach x (entget tbl)
    (if (= 'ENAME (type (cdr x)))
      (cond
        ((member (cdr x) ens) (setq res (cons (cdr x) res)))
        ((and (member (car x) '(340 360))
              (= "TABLECONTENT" (cdr (assoc 0 (entget (cdr x)))))
         )
         (foreach y (entget (cdr x))
           (if (and (= 'ENAME (type (cdr y))) (member (cdr y) ens))
             (setq res (cons (cdr y) res))
           )
         )
        )
      )
    )
  )
  res
)

;;;  Tables a link lists as its users and that still exist (an erased table returns no data).
;;;  A table content is reported as its table, or as itself when its owner is not a table:
(defun Dyl:DataLinkUsers (dl / ed own res)
  (foreach x (entget dl)
    (if (and (= 330 (car x)) (setq ed (entget (cdr x))))
      (cond
        ((= "ACAD_TABLE" (cdr (assoc 0 ed))) (setq res (cons (cdr x) res)))
        ((= "TABLECONTENT" (cdr (assoc 0 ed)))
         (setq own (cdr (assoc 330 ed))
               res (cons (if (and own (= "ACAD_TABLE" (cdr (assoc 0 (entget own))))) own (cdr x)) res)
         )
        )
      )
    )
  )
  res
)

;;;  Every link of the drawing as a link record (see the top of this file):
(defun Dyl:DataLinkInfo (/ links ens use ss i tbl)
  (setq links (Dyl:DataLinkList)
        ens   (mapcar 'cadr links)
  )
  (if (and ens (setq ss (ssget "_X" '((0 . "ACAD_TABLE")))))
    (repeat (setq i (sslength ss))
      (setq tbl (ssname ss (setq i (1- i))))
      (foreach e (Dyl:DataLinkPtrs tbl ens) (setq use (Dyl:DataLinkAdd e tbl use)))
    )
  )
  (foreach e ens
    (foreach x (Dyl:DataLinkUsers e) (setq use (Dyl:DataLinkAdd e x use)))
  )
  (mapcar
    '(lambda (l / ed fil)
       (setq ed  (entget (cadr l))
             fil (Dyl:DataLinkFile ed)
       )
       (list (car l)
             (cadr l)
             (cond ((not fil) "No source") ((Dyl:DataLinkFound fil) "OK") ("Missing file"))
             (cdr (assoc (cadr l) use))
             (cond (fil) (""))
             (cond ((cdr (assoc 302 ed))) (""))
       )
     )
    links
  )
)

;;;  Delete a data link, returns T when it is gone:
(defun Dyl:DataLinkDelete (name ent / dict)
  (if
    (vl-catch-all-error-p
      (vl-catch-all-apply '(lambda () (vla-delete (vlax-ename->vla-object ent))))
    )
    (progn
      (if (setq dict (cdr (assoc -1 (dictsearch (namedobjdict) "ACAD_DATALINK"))))
        (dictremove dict name)
      )
      (entdel ent)
    )
  )
  (not (entget ent))
)

;;;  Delete the links of a list of link records inside one undo group, returns the number deleted:
(defun Dyl:DataLinkDeleteAll (lst / doc n)
  (setq doc (vla-get-ActiveDocument (vlax-get-acad-object))
        n   0
  )
  (vla-StartUndoMark doc)
  (foreach r lst (if (Dyl:DataLinkDelete (car r) (cadr r)) (setq n (1+ n))))
  (vla-EndUndoMark doc)
  n
)

;;;  Layouts of a list of tables, e.g. "Model, Layout1":
(defun Dyl:DataLinkWhere (tbls / ed res)
  (foreach e tbls
    (setq ed (entget e)
          res (Dyl:DataLinkAdd 0
                               (cond
                                 ((cdr (assoc 410 ed)))
                                 ((= "ACAD_TABLE" (cdr (assoc 0 ed))) "a block definition")
                                 ("unknown")
                               )
                               res
              )
    )
  )
  (Remote>>LM:lst->str (cdar res) ", ")
)

;;-------------------------=={ Window }==------------------------;;

;;  The window is Res\Dyl-DataLinks.xaml. The functions below run inside c:Dyl-DataLinks and
;;  use its local variables: dl:lst (link records), dl:sel (names of the selected links),
;;  dl:msg (what the last button did, shown under the list).

;;;  The values of the window:
(defun Dyl:DataLinkWinVals (/ names)
  (setq names (mapcar 'car dl:lst))
  (list (cons "lst/list"
              (mapcar '(lambda (r) (strcat (car r) "\t" (caddr r) "\t" (itoa (length (cadddr r))) "\t" (nth 4 r))) dl:lst)
        )
        (cons "lst"
              (cond
                ((Remote>>LM:lst->str (mapcar 'itoa (vl-remove nil (mapcar '(lambda (n) (vl-position n names)) dl:sel))) " "))
                ("")
              )
        )
        ;;  While no link is selected: how many, unused, with a missing file:
        (cons "src"
              (strcat (itoa (length dl:lst)) " data link(s): "
                      (itoa (length (vl-remove-if 'cadddr dl:lst))) " unused, "
                      (itoa (length (vl-remove-if-not '(lambda (r) (= "Missing file" (caddr r))) dl:lst)))
                      " with a missing file."
              )
        )
        (cons "use" "Select one or more links.")
        ;;  The link picked: its source and its tables:
        (cons "src/by" (mapcar '(lambda (r) (list (strcat "Source: " (if (= "" (nth 5 r)) "(none)" (nth 5 r))))) dl:lst))
        (cons "use/by"
              (mapcar '(lambda (r)
                         (list (if (cadddr r)
                                 (strcat "Used by " (itoa (length (cadddr r))) " table(s) in: " (Dyl:DataLinkWhere (cadddr r)))
                                 "Not used by any table: it can be deleted safely."
                               )
                         )
                       )
                      dl:lst
              )
        )
        (cons "error" (cond (dl:msg) ("")))
  )
)

;;;  Select every link that matches a test (applied to a link record), msg when none does:
(defun Dyl:DataLinkWinSelect (test msg)
  (setq dl:sel (mapcar 'car (vl-remove-if-not test dl:lst)))
  (if (not dl:sel) (setq dl:msg msg))
)

;;;  Delete the selected links, after a question:
(defun Dyl:DataLinkWinDelete (/ sel use n)
  (setq sel (vl-remove-if-not '(lambda (r) (member (car r) dl:sel)) dl:lst)
        use (vl-remove-if-not 'cadddr sel)
  )
  (if
    (and sel
         (Agl:Ask
           (vl-remove nil
                      (list (strcat "Delete " (itoa (length sel)) " data link(s)? This can be undone with U.")
                            (if use
                              (strcat (itoa (length use)) " of them are used by tables: the tables are kept, but no longer linked to Excel.")
                            )
                      )
           )
           "Delete"
           "Cancel"
         )
    )
    (setq n      (Dyl:DataLinkDeleteAll sel)
          dl:sel nil
          dl:msg (strcat (itoa n) " data link(s) deleted"
                         (if (< n (length sel)) (strcat ", " (itoa (- (length sel) n)) " could not be deleted.") ".")
                 )
    )
  )
)

;;;  Run the command of the list lst, then answer Enter (four times at most) while it still
;;;  waits for input, so it never stays open:
(defun Dyl:DataLinkCmd (lst / i)
  (vl-catch-all-apply 'vl-cmdf lst)
  (setq i 0)
  (while (and (> (logand (getvar "CMDACTIVE") 1) 0) (< i 4))
    (vl-catch-all-apply 'vl-cmdf '(""))
    (setq i (1+ i))
  )
)

;;;  The tables of the selected links in a layout (the ones a selection set can hold), updated
;;;  by DATALINKUPDATE; the window says when they are all in block definitions:
(defun Dyl:DataLinkWinUpdate (/ upd ss)
  (foreach r dl:lst
    (if (member (car r) dl:sel)
      (foreach e (cadddr r)
        (if (and (assoc 410 (entget e)) (not (member e upd))) (setq upd (cons e upd)))
      )
    )
  )
  (if upd
    (progn
      (setq ss (ssadd))
      (foreach e upd (ssadd e ss))
      (princ (strcat "\nUpdating " (itoa (sslength ss)) " table(s) from their data links..."))
      ;;  Dyl:DataLinkCmd never leaves the command waiting for input:
      (Dyl:DataLinkCmd (list "_.DATALINKUPDATE" "_U" ss ""))
      (setq dl:msg (strcat (itoa (sslength ss)) " table(s) updated."))
    )
    (setq dl:msg (if (vl-some 'cadddr (vl-remove-if-not '(lambda (r) (member (car r) dl:sel)) dl:lst))
                   "The tables of these links are in block definitions: update them from the Data Link Manager."
                   "These links are not used by any table."
                 )
    )
  )
)

;;-------------------------=={ Commands }==------------------------;;

;;; Data Links
;;; Lists the data links of the drawing with their status and tables, and deletes the unused or broken ones.
(defun c:Dyl-DataLinks (/ dl:lst dl:sel dl:msg res sta)
  (if (not (Dyl:DataLinkList))
    (princ "\nNo data links in this drawing.")
    ;;  Every button closes the window; the Lisp does what it asks and shows it again, but the
    ;;  Data Link Manager (2), run once the window is closed:
    (while
      (progn
        (setq dl:lst (Dyl:DataLinkInfo)
              res    (Agl:WinShow "Dyl-DataLinks.xaml" (Dyl:DataLinkWinVals))
              sta    (car res)
              dl:msg nil
        )
        (if (and sta (< 2 sta))
          (setq dl:sel (mapcar '(lambda (i) (car (nth i dl:lst))) (read (strcat "(" (cond ((cdr (assoc "lst" (cdr res)))) ("")) ")"))))
        )
        (cond
          ((= 3 sta) (Dyl:DataLinkWinUpdate))
          ((= 4 sta) (Dyl:DataLinkWinDelete))
          ((= 5 sta) (Dyl:DataLinkWinSelect '(lambda (r) (not (cadddr r))) "Every data link is used by a table."))
          ((= 6 sta) (Dyl:DataLinkWinSelect '(lambda (r) (= "Missing file" (caddr r))) "Every source file was found."))
        )
        (and sta (< 2 sta) (Dyl:DataLinkList))
      )
    )
  )
  ;;  The last link deleted closes the window: what was done is said here:
  (if (and dl:msg (not (Dyl:DataLinkList))) (princ (strcat "\n" dl:msg)))
  (if (= 2 sta) (vla-SendCommand (vla-get-ActiveDocument (vlax-get-acad-object)) "_.DATALINK "))
  (princ)
)

;;; Purge Data Links
;;; Deletes every data link that no table uses, and lists the used links whose Excel file is missing.
(defun c:Pst-DataLinkPurge (/ lst unu mis n)
  (setq lst (Dyl:DataLinkInfo)
        unu (vl-remove-if 'cadddr lst)
        mis (vl-remove-if-not '(lambda (r) (and (cadddr r) (= "Missing file" (caddr r)))) lst)
  )
  (cond
    ((not lst) (princ "\nNo data links in this drawing."))
    ((not unu) (princ (strcat "\nNo unused data link: all " (itoa (length lst)) " are used by tables.")))
    (T
     (princ (strcat "\nUnused data links: " (Remote>>LM:lst->str (mapcar 'car unu) ", ")))
     (initget "Yes No")
     (if (/= "No" (getkword (strcat "\nDelete " (itoa (length unu)) " unused data link(s)? [Yes/No] <Yes>: ")))
       (progn
         (setq n (Dyl:DataLinkDeleteAll unu))
         (princ (strcat "\n" (itoa n) " data link(s) deleted"
                        (if (< n (length unu)) (strcat ", " (itoa (- (length unu) n)) " could not be deleted.") ".")
                )
         )
       )
     )
    )
  )
  (if mis
    (princ (strcat "\nUsed data links with a missing Excel file: "
                   (Remote>>LM:lst->str (mapcar 'car mis) ", ")
                   "\nRun Dyl-DataLinks to review them."
           )
    )
  )
  (princ)
)

(princ)
