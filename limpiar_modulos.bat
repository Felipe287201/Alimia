@echo off
chcp 65001 >nul
cd /d "%~dp0Alimia.Api"
echo Borrando los modulos que no son Productos...

del /q "Controllers\AutenticacionController.cs"
del /q "Controllers\CatalogosController.cs"
del /q "Controllers\PedidosController.cs"
del /q "Controllers\ProveedoresController.cs"
del /q "Controllers\UsuariosController.cs"

del /q "Servicios\CatalogoServicio.cs"
del /q "Servicios\PedidoServicio.cs"
del /q "Servicios\ProveedorServicio.cs"
del /q "Servicios\UsuarioServicio.cs"

del /q "Servicios\Interfaces\ICatalogoServicio.cs"
del /q "Servicios\Interfaces\IPedidoServicio.cs"
del /q "Servicios\Interfaces\IProveedorServicio.cs"
del /q "Servicios\Interfaces\IUsuarioServicio.cs"

rmdir /s /q "Dtos\Catalogos"
rmdir /s /q "Dtos\Pedidos"
rmdir /s /q "Dtos\Proveedores"
rmdir /s /q "Dtos\Usuarios"

echo.
echo Listo. Quedo solo el modulo de Productos.
echo Vuelve a Visual Studio y compila con Ctrl + Shift + B.
echo.
pause
(goto) 2>nul & del "%~f0"
