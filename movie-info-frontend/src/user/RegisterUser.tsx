import { type SubmitEvent, useState } from "react";
import { Link } from "react-router-dom";

import { usePageTitle } from "../utilities/pageTitle";
import {
  describeFailedRequest,
  describeFailedResponse,
} from "../utilities/utilities";

export interface RegisterResponse {
  type: string;
  title: string;
  status: number;
  errors: { error: string[] };
}

function RegisterUser() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  // The email of the account just registered, once registering has worked
  const [registeredEmail, setRegisteredEmail] = useState("");

  usePageTitle("Register");

  async function handleRegister(e: SubmitEvent) {
    e.preventDefault();
    setError("");

    try {
      const response = await fetch("/api/register", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email, password }),
      });

      if (response.ok) {
        setRegisteredEmail(email);
      } else {
        // The backend lists what is wrong with emails or passwords; any
        // other failure (e.g. the backend being down) has no such list, and
        // may not even be JSON.
        const data = (await response
          .clone()
          .json()
          .catch(() => null)) as RegisterResponse | null;
        if (data?.errors) {
          const messages = Object.values(
            data.errors as Record<string, string[]>,
          )
            .flat()
            .join(" ");
          setError(messages);
        } else {
          setError(
            `${await describeFailedResponse("Registration", response)} Please try again.`,
          );
        }
      }
    } catch (error) {
      setError(describeFailedRequest("Registration", error));
    }
  }

  return (
    <div className="auth-page">
      <h1>Register</h1>
      {/* A note, not a heading */}
      <p className="auth-note">
        Hey there! This page is technically accessible to the public, and you
        can make accounts here, but since accounts have to be manually enabled
        in the database, it's pointless for anyone but me to make them. It's
        just a convenience page for me, the admin.
      </p>
      {registeredEmail !== "" ? (
        <>
          <p role="status">
            The account for {registeredEmail} was registered. It can log in now,
            but can't search until it has been enabled in the database.
          </p>
          <p>
            <Link to="/login">Back to login</Link>
          </p>
        </>
      ) : (
        <form onSubmit={handleRegister}>
          <div className="form-field">
            <label htmlFor="email">Email</label>
            <input
              id="email"
              type="text"
              autoComplete="username"
              inputMode="email"
              autoCapitalize="none"
              spellCheck={false}
              value={email}
              onChange={(e) => {
                setEmail(e.target.value);
              }}
              required
            />
          </div>
          <div className="form-field">
            <label htmlFor="password">Password</label>
            <input
              id="password"
              type="password"
              autoComplete="new-password"
              value={password}
              onChange={(e) => {
                setPassword(e.target.value);
              }}
              required
            />
          </div>
          {error && (
            <p className="error-message" role="alert">
              {error}
            </p>
          )}
          <div className="form-actions">
            <button type="submit">Register</button>
          </div>
        </form>
      )}
    </div>
  );
}

export default RegisterUser;
