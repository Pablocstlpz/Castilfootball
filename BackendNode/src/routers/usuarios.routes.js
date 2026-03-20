import { Router } from "express";
import {
  getUsuarios,
  getUsuario,
  addUsuario,
  updateUsuario,
  delUsuario,
} from "../controllers/usuarios.cotroller.js";

const router = Router();

router.get("/usuarios", getUsuarios);
router.get("/usuarios/:id", getUsuario);
router.post("/usuarios", addUsuario);
router.put("/usuarios/:id", updateUsuario);
router.delete("/usuarios/:id", delUsuario);

export { router as usuariosRoutes };
