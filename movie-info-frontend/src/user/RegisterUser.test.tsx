import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { describe, expect, it } from "vitest";

import RegisterUser from "./RegisterUser";

// screen.logTestingPlaygroundURL();
describe("RegisterUser", () => {
  describe("When using good registration info", () => {
    it("Should register user successfully", async () => {
      render(
        <MemoryRouter initialEntries={["/register"]}>
          <Routes>
            <Route path="/register" element={<RegisterUser />} />
            <Route path="/login" element={<p>Next page</p>} />
          </Routes>
        </MemoryRouter>,
      ); // MemoryRouter required to use navigate()
      const email = screen.getByLabelText("Email");
      fireEvent.change(email, { target: { value: "test@example.com" } });
      const password = screen.getByLabelText("Password");
      fireEvent.change(password, { target: { value: "Pass123!@#" } });
      const registerButton = screen.getByRole("button", { name: "Register" });
      fireEvent.click(registerButton);

      // Success says so, in place of the form, and links back to /login
      expect(await screen.findByRole("status")).toHaveTextContent(
        "The account for test@example.com was registered. It can log in now, but can't search until it has been enabled in the database.",
      );
      expect(
        screen.queryByRole("button", { name: "Register" }),
      ).not.toBeInTheDocument();
      fireEvent.click(screen.getByRole("link", { name: "Back to login" }));
      expect(await screen.findByText("Next page")).toBeInTheDocument();
    });
  });
  describe("When using a bad email for registration", () => {
    it("Should show error 'Email <email> is invalid.'", async () => {
      render(
        <MemoryRouter>
          <RegisterUser />
        </MemoryRouter>,
      );
      const email = screen.getByLabelText("Email");
      fireEvent.change(email, { target: { value: "error" } });
      const password = screen.getByLabelText("Password");
      fireEvent.change(password, { target: { value: "error" } });
      const registerButton = screen.getByRole("button", { name: "Register" });
      fireEvent.click(registerButton);
      const registrationFailed = await screen.findByText(
        "Email 'error' is invalid.",
      );
      expect(registrationFailed).toBeInTheDocument();
    });
  });
});
