import React from "react";
import { Outlet } from "react-router-dom";
import Navbar from "../components/Navbar";
import Footer from "../components/Footer";

function Layout() {
  return (
    <>
      <div className="w-full">
        <div className="container mx-auto">
          <Outlet />
        </div>
      </div>
    </>
  );
}

export default Layout;
