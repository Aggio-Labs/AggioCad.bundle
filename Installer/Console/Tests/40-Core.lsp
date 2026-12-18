;; 40-Core.lsp - tests of the bench: AggioCad.Core.dll reads each data file as the Lisp does
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded by Installer\Console\Bench.lsp. While AggioCad.Core.dll is loaded, Agl:CsvRead
;;  and Agl:CsvHead give what its Agl:Data and Agl:DataHead read; without it, the Lisp reads
;;  the file itself (Remote>>Agl:CsvReadLisp). Both must give the same rows (see Versions And
;;  Updates in the conventions): a test per CSV file of the bundle compares them, in
;;  AutoCAD itself, where the witness tests of Installer\Core\Tests only compare files.
;;  Skipped with -NoCore, or when the DLL did not load (an INFO line says why).

;;; The names of the header of a CSV file as the Lisp reads them, without the core (the
;;; second branch of Agl:CsvHead, Remote\Agl-Sub.lsp).
;;; fle - the full path of the file
;;; Returns the names, nil when the file cannot be read.
(defun Bench:CsvHeadLisp (fle / des str)
  (if (setq des (open fle "r"))
    (progn
      (setq str (read-line des))
      (close des)
      (if str
        (mapcar '(lambda (x) (vl-string-trim " " x))
                (Agl:LM:csv->lst (vl-string-left-trim (strcat (chr 239) (chr 187) (chr 191)) str)
                                 (cond ((vl-string-search ";" str) ";") ((vl-string-search "\t" str) "\t") (","))
                                 0
                )
        )
      )
    )
  )
)

;;; Compare what the core and the Lisp read of a CSV file: its header, then its rows cut or
;;; padded to as many cells as its header has, then to one cell more.
;;; fle - the full path of the file
;;; Returns nil; the differences are failures of the running test.
(defun Bench:CoreCompare (fle / head n)
  (if (not Agl:Data)
    (Bench:Skip (if *bench:core* "AggioCad.Core.dll did not load" "-NoCore"))
  )
  (setq head (Bench:CsvHeadLisp fle)
        n    (max 1 (length head))
  )
  (Bench:Equal (Agl:DataHead fle) head "the header")
  (Bench:Equal (Agl:Data fle n) (Remote>>Agl:CsvReadLisp fle n) (strcat "the rows of " (itoa n) " cells"))
  (Bench:Equal (Agl:Data fle (1+ n)) (Remote>>Agl:CsvReadLisp fle (1+ n)) "the rows of one cell more")
  nil
)

;;; The CSV files of a folder and of its sub-folders, but those of MyTools (the module of the
;;; user, not committed).
;;; dir - the full path of the folder
;;; Returns their full paths, in the order of the names.
(defun Bench:CsvFiles (dir)
  (append
    (mapcar '(lambda (f) (strcat dir "\\" f)) (acad_strlsort (cond ((vl-directory-files dir "*.csv" 1)) ('()))))
    (apply 'append
           (mapcar '(lambda (d) (Bench:CsvFiles (strcat dir "\\" d)))
                   (acad_strlsort (vl-remove-if '(lambda (d) (wcmatch (strcase d) ".,..,MYTOOLS"))
                                                (cond ((vl-directory-files dir nil -1)) ('()))
                                  )
                   )
           )
    )
  )
)

(Bench:Test "Core" "AggioCad.Core.dll loaded"
            '(lambda ()
               (if (not *bench:core*)
                 (Bench:Skip "-NoCore")
               )
               (Bench:True Agl:Data "Agl:Data defined")
               (Bench:True Agl:DataDrop "Agl:DataDrop defined")
             )
)

(foreach file (Bench:CsvFiles (Bench:Path "Contents"))
  (Bench:Test "Core"
              (substr file (+ 2 (strlen *bench:root*)))
              (list 'lambda nil (list 'Bench:CoreCompare file))
  )
)
