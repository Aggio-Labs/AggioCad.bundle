;; 30-Csv.lsp - tests of the bench: the CSV functions of the host (Remote\Agl-Basics.lsp,
;; Remote\Agl-Sub.lsp)
;; Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
;;
;;  Loaded by Installer\Console\Bench.lsp. Every data file of AggioCad is read and written by
;;  these functions (see User Files in the conventions): the cells cut and quoted, and a file
;;  written then read again, with AggioCad.Core.dll loaded (Agl:Data, its file dropped by
;;  Agl:CsvWrite) or not. The files go to the folder of the run (*bench:work*).

(Bench:Test "Csv" "A line cut on its separator"
            '(lambda ()
               (Bench:Equal (Agl:LM:str->lst "a;b;;c" ";") '("a" "b" "" "c") "Agl:LM:str->lst")
               (Bench:Equal (Agl:LM:lst->str '("a" "b" "c") ",") "a,b,c" "Agl:LM:lst->str")
             )
)

(Bench:Test "Csv" "Quoted cells keep their separator and quotes"
            '(lambda ()
               (Bench:Equal (Agl:LM:csv->lst "a;\"b;c\";d" ";" 0) '("a" "b;c" "d") "a separator in quotes")
               (Bench:Equal (Agl:LM:csv->lst "\"say \"\"hi\"\"\";x" ";" 0) '("say \"hi\"" "x") "doubled quotes")
               (Bench:Equal (Agl:LM:lst->csv '("a" "b;c" "say \"hi\"") ";")
                            "a;\"b;c\";\"say \"\"hi\"\"\""
                            "Agl:LM:lst->csv"
               )
             )
)

(Bench:Test "Csv" "A file written is read back"
            '(lambda (/ csv)
               (setq csv (strcat *bench:work* "\\Csv-RoundTrip.csv"))
               (Bench:True (Agl:CsvWrite '(("Name" "Value") ("a" "1") ("b;c" "2") ("" "")) csv) "Agl:CsvWrite")
               (Bench:Equal (Agl:CsvHead csv) '("Name" "Value") "Agl:CsvHead")
               ;;  A row of empty cells is a line of separators only, kept as a row:
               (Bench:Equal (Agl:CsvRead csv 2) '(("a" "1") ("b;c" "2") ("" "")) "Agl:CsvRead")
               (Bench:Equal (Agl:CsvRead csv 3) '(("a" "1" "") ("b;c" "2" "") ("" "" "")) "padded to 3 cells")
               (Bench:Equal (Agl:CsvRead csv 1) '(("a") ("b;c") ("")) "cut to 1 cell")
             )
)

(Bench:Test "Csv" "A file written again is read again"
            '(lambda (/ csv)
               ;;  Same size, written within the same second: the core of AggioCad must not
               ;;  give the rows it kept of the first one (Agl:CsvWrite drops them):
               (setq csv (strcat *bench:work* "\\Csv-Again.csv"))
               (Agl:CsvWrite '(("Name" "Value") ("a" "1")) csv)
               (Bench:Equal (Agl:CsvRead csv 2) '(("a" "1")) "first read")
               (Agl:CsvWrite '(("Name" "Value") ("b" "2")) csv)
               (Bench:Equal (Agl:CsvRead csv 2) '(("b" "2")) "read after the second write")
             )
)

(Bench:Test "Csv" "A file that does not exist"
            '(lambda (/ csv)
               (setq csv (strcat *bench:work* "\\Csv-Missing.csv"))
               (Bench:Equal (Agl:CsvRead csv 2) nil "Agl:CsvRead")
               (Bench:Equal (Agl:CsvHead csv) nil "Agl:CsvHead")
             )
)

;;; Agl:UserFile while the test below runs: the user copy of the aliases is the file
;;; *bench:aliases*, any other file the one Agl:UserFile gives (*bench:userfile*).
(defun Bench:AliasUserFile (path)
  (if (= path *agl:alias) *bench:aliases* (*bench:userfile* path))
)

(Bench:Test "Csv" "A user copy of the aliases gets the new default aliases"
            '(lambda (/ res)
               ;;  Agl:AliasRead reads the user copy (User\Resources\Aliases.csv) in place of
               ;;  the default, which a clone without User folder never shows: the copy given
               ;;  here keeps DIAG and removed CHCOLOR (a row without command).
               (setq *bench:aliases*  (strcat *bench:work* "\\Aliases-User.csv")
                     *bench:userfile* Agl:UserFile
                     Agl:UserFile     Bench:AliasUserFile
               )
               (Agl:CsvWrite '(("Alias" "Command") ("C:DIAG" "C:AGL-DIAGNOSTICS") ("C:CHCOLOR" "")) *bench:aliases*)
               (setq res          (vl-catch-all-apply 'Agl:AliasRead nil)
                     Agl:UserFile *bench:userfile*
               )
               (Bench:True (not (vl-catch-all-error-p res)) "Agl:AliasRead runs")
               (if (not (vl-catch-all-error-p res))
                 (progn
                   (Bench:Equal (assoc "DIAG" res) '("DIAG" . "AGL-DIAGNOSTICS") "an alias of the copy kept")
                   (Bench:Equal (assoc "CHCOLOR" res) nil "a default alias removed never comes back")
                   (Bench:True (assoc "BATCH-INSERT" res) "a default alias the copy does not have added")
                 )
               )
             )
)
