;; Dyl-Paths - the paths of the Dynalisp module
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
;;
;;-------------------------=={ End of Licence }==------------------------;;

;;  Loaded at startup with the other Remote files, before the Apps. Only this module
;;  points to its folders: its own folder is given by the host (Agl:ModuleRoot, the host
;;  API), never named by it. The data files of the host (the templates, the plot styles,
;;  the dictionaries, AEC\Standard...) are in its Res folder (Agl:ResDir).


;;  Dynalisp module paths:
(setq *dyl:dyl       (Agl:ModuleRoot "Dynalisp")
      *dyl:dylres    (strcat *dyl:dyl "\\Res")
      *dyl:layerlist (strcat *dyl:dylres "\\Layer\\List")
)

(princ)
