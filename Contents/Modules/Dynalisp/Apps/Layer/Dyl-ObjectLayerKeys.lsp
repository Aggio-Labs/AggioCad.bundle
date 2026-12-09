;; Dyl-ObjectLayerKeys - Assign a layer key to the new objects of each kind (dimensions, leaders, text...)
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

;;  The kinds of objects, their keys (ObjectLayerKeys.csv) and the Auto layer keys setting are
;;  in Modules\Dynalisp\Remote\Dyl-LayerKey.lsp (Object layer keys); the reactors that move
;;  the new objects are those of DynALisp.Windows.dll (Installer\Windows\Reactors.cs).

;;-------------------------=={ Object Layer Keys window }==------------------------;;

;;  The window is Res\Dyl-ObjectLayerKeys.xaml, a list of rows edited in the window (Reset
;;  Selected and Reset All too, with no call to the Lisp). The functions below run inside
;;  Dyl:ObjectKeysDialog and use its local variables: ol:lst (the keys of the kinds being
;;  edited, ((id key) ...) in the order of *olk:objects*), ol:sel (the indexes of the kinds
;;  selected), ol:keys (the keys of the Layer key list, "" first: none), ol:lks (the layer
;;  keys, see Remote>>Dyl:LayerKeyRead).

;;  The layer the key key gives in this drawing (in the active phase while auto-phase is on),
;;  as text: missing layers say so, an undefined key too:
(defun Dyl:ObjectKeysLayer (key / rec lay)
  (cond
    ((= "" key) "Current layer")
    ((not (setq rec (assoc key ol:lks))) (strcat key " (key not defined)"))
    ((tblsearch "LAYER" (setq lay (Remote>>Dyl:LayerKeyName rec))) lay)
    ((strcat lay " (created when used)"))
  )
)

;;  The rows of the window for the keys lst ((id key) ...): (id kind key layer) for each kind
;;  of *olk:objects*:
(defun Dyl:ObjectKeysRows (lst / k)
  (mapcar '(lambda (o)
             (setq k (cond ((cadr (assoc (car o) lst))) ("")))
             (list (car o) (cadr o) k (Dyl:ObjectKeysLayer k))
           )
          *olk:objects*
  )
)

;;  The keys of the Layer key list: none, then the layer keys and the keys of the kinds that
;;  are not defined, sorted:
(defun Dyl:ObjectKeysKeys (/ lst)
  (setq lst (mapcar 'car ol:lks))
  (foreach x ol:lst (if (and (/= "" (cadr x)) (not (member (cadr x) lst))) (setq lst (cons (cadr x) lst))))
  (cons "" (vl-sort lst '(lambda (a b) (< (strcase a) (strcase b)))))
)

;;  The Object Layer Keys window: the key of the new objects of each kind (see *olk:objects*).
;;  The open button of the key closes it with 3: the Layer Keys window, a key double-clicked
;;  there given to the kinds selected, then this one again. OK saves ObjectLayerKeys.csv.
;;  Returns T when saved:
(defun Dyl:ObjectKeysDialog (/ ol:lst ol:sel ol:keys ol:lks res sta k)
  (setq ol:lst (Remote>>Dyl:ObjectKeysRead)
        sta    3
  )
  (while (= 3 sta)
    (setq ol:lks  (Remote>>Dyl:LayerKeyRead)
          ol:keys (Dyl:ObjectKeysKeys)
          res     (Dyl:WinShow
                    "Dyl-ObjectLayerKeys.xaml"
                    (list (cons "ol/rows" (Dyl:ObjectKeysRows ol:lst))
                          (cons "ol/defs" (Dyl:ObjectKeysRows (Remote>>Dyl:ObjectKeysDefaults)))
                          (cons "ol.sel" (cond ((Remote>>LM:lst->str (mapcar 'itoa ol:sel) " ")) ("")))
                          (cons "okk/list"
                                (mapcar '(lambda (x)
                                           (cond ((= "" x) "(None: the current layer)") ((assoc x ol:lks) x) ((strcat x "   (not defined)")))
                                         )
                                        ol:keys
                                )
                          )
                          (cons "okk/vals" ol:keys)
                          (cons "okk/lays" (mapcar 'Dyl:ObjectKeysLayer ol:keys))
                          (cons "ons"
                                (cond
                                  ((not (Remote>>Dyl:ObjectKeysAuto-p)) "Auto layer keys is off: turn it on in Dyl-Settings (Reactors) to use these keys.")
                                  ((not (Dyl:ReactorsOn-p)) "Auto layer keys is on, but the DynALisp reactors are off (Dyl-Settings).")
                                  ("Auto layer keys is on: the objects made by a command go to these layer keys when it ends.")
                                )
                          )
                    )
                  )
          sta     (car res)
    )
    ;;  The rows as edited, and the kinds selected:
    (if (member sta '(1 3))
      (setq ol:lst (mapcar '(lambda (r) (list (car r) (caddr r))) (cdr (assoc "ol/rows" (cdr res))))
            ol:sel (read (strcat "(" (cond ((cdr (assoc "ol.sel" (cdr res)))) ("")) ")"))
      )
    )
    ;;  A key double-clicked in the Layer Keys window, to the kinds selected:
    (if (and (= 3 sta) ol:sel (setq k (Remote>>Dyl:LayerKeyPick (cadr (nth (car ol:sel) ol:lst)))))
      (foreach i ol:sel (setq ol:lst (Remote>>Dyl:ListSubst ol:lst i (list (car (nth i ol:lst)) k))))
    )
  )
  (cond
    ((/= 1 sta) nil)
    ((Remote>>Dyl:ObjectKeysWrite ol:lst) (princ "\nObject layer keys saved.") T)
    ((alert (strcat "\nError: the object layer keys could not be saved to\n" (Dyl:UserFileW *olk:file*) "\n(is it open in Excel?)")))
  )
)

;;-------------------------=={ Commands }==------------------------;;

;; Object Layer Keys
;; Opens a window to assign a layer key to the new dimensions, leaders, text and other common objects.

(defun c:Dyl-ObjectLayerKeys ()
  (Dyl:ObjectKeysDialog)
  (princ)
)
